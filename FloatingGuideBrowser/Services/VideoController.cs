using System.Globalization;
using System.Text.Json;
using Microsoft.Web.WebView2.Wpf;

namespace FloatingGuideBrowser.Services;

public enum VideoCommandResult
{
    Success,
    NoVideoFound,
    WebViewNotReady,
    JavascriptError
}

public sealed record VideoStatus(
    bool HasVideo,
    bool IsPaused,
    string Title,
    double CurrentTime,
    double Duration,
    double PlaybackRate,
    string? Episode);

public sealed class VideoController(IWebView2 webView)
{
    private bool _statusErrorLogged;

    public Task<VideoCommandResult> TogglePlayPauseAsync() => ExecuteAsync("""
        (() => {
            const videos = Array.from(document.querySelectorAll('video'));
            if (videos.length === 0) return 'NoVideoFound';

            const playing = videos.filter(video => !video.paused && !video.ended);
            if (playing.length > 0) {
                playing.forEach(video => video.pause());
                return `Success|pause|videos=${playing.length}/${videos.length}`;
            }

            const score = video => {
                const rect = video.getBoundingClientRect();
                const visible = rect.width > 0 && rect.height > 0 &&
                    getComputedStyle(video).visibility !== 'hidden';
                return (visible ? rect.width * rect.height : 0) +
                    (video.readyState >= 2 ? 1000000000 : 0);
            };
            const video = videos.reduce((best, current) => score(current) > score(best) ? current : best);
            const index = videos.indexOf(video);
            video.play().catch(error => console.warn('FloatingGuideBrowser play failed', error));
            return video.paused
                ? `JavascriptError|play-not-started|video=${index + 1}/${videos.length}|ready=${video.readyState}`
                : `Success|play|video=${index + 1}/${videos.length}|ready=${video.readyState}`;
        })()
        """);

    public Task<VideoCommandResult> SeekBackwardAsync(double seconds) => SeekAsync(-Math.Abs(seconds));

    public Task<VideoCommandResult> SeekForwardAsync(double seconds) => SeekAsync(Math.Abs(seconds));

    public Task<VideoCommandResult> IncreasePlaybackRateAsync() => AdjustPlaybackRateAsync(1);

    public Task<VideoCommandResult> DecreasePlaybackRateAsync() => AdjustPlaybackRateAsync(-1);

    public async Task<VideoStatus?> GetStatusAsync()
    {
        if (webView.CoreWebView2 is null)
        {
            return null;
        }

        try
        {
            var jsonResult = await webView.CoreWebView2.ExecuteScriptAsync("""
                (() => {
                    const cleanTitle = value => (value ?? '')
                        .trim()
                        .replace(/_哔哩哔哩_bilibili$/, '')
                        .replace(/\s*-\s*哔哩哔哩$/, '');
                    const title = cleanTitle(
                        document.querySelector('h1.video-title, h1.title')?.textContent || document.title) ||
                        '未命名视频';
                    const videos = Array.from(document.querySelectorAll('video'));
                    if (videos.length === 0) {
                        return {
                            HasVideo: false,
                            IsPaused: true,
                            Title: title,
                            CurrentTime: 0,
                            Duration: 0,
                            PlaybackRate: 1,
                            Episode: null
                        };
                    }

                    const score = video => {
                        const rect = video.getBoundingClientRect();
                        const visible = rect.width > 0 && rect.height > 0 &&
                            getComputedStyle(video).visibility !== 'hidden';
                        return (visible ? rect.width * rect.height : 0) +
                            (!video.paused && !video.ended ? 1000000000 : 0);
                    };
                    const video = videos.reduce(
                        (best, current) => score(current) > score(best) ? current : best);

                    let episode = null;
                    const state = window.__INITIAL_STATE__;
                    const currentBvid = location.pathname.match(/\/video\/(BV[a-zA-Z0-9]+)/i)?.[1]?.toUpperCase();
                    const sections = state?.videoData?.ugc_season?.sections;
                    const seasonEpisodes = Array.isArray(sections)
                        ? sections.flatMap(section => section?.episodes ?? [])
                        : [];
                    const seasonIndex = seasonEpisodes.findIndex(
                        item => item?.bvid?.toUpperCase() === currentBvid);
                    if (seasonEpisodes.length > 1 && seasonIndex >= 0) {
                        const currentEpisode = seasonEpisodes[seasonIndex];
                        const episodeTitle = cleanTitle(
                            currentEpisode?.title ||
                            currentEpisode?.arc?.title ||
                            currentEpisode?.page?.part);
                        episode = `合集 ${seasonIndex + 1}/${seasonEpisodes.length}` +
                            (episodeTitle ? ` · ${episodeTitle}` : '');
                    } else {
                        const pages = state?.videoData?.pages;
                        if (Array.isArray(pages) && pages.length > 1) {
                            const requestedPage = Number.parseInt(
                                new URL(location.href).searchParams.get('p') ?? '1', 10);
                            const pageIndex = Number.isFinite(requestedPage)
                                ? Math.min(pages.length, Math.max(1, requestedPage))
                                : 1;
                            const episodeTitle = cleanTitle(pages[pageIndex - 1]?.part);
                            episode = `P${pageIndex}/${pages.length}` +
                                (episodeTitle ? ` · ${episodeTitle}` : '');
                        }
                    }

                    return {
                        HasVideo: true,
                        IsPaused: video.paused || video.ended,
                        Title: title,
                        CurrentTime: Number.isFinite(video.currentTime) ? video.currentTime : 0,
                        Duration: Number.isFinite(video.duration) ? video.duration : 0,
                        PlaybackRate: Number.isFinite(video.playbackRate) ? video.playbackRate : 1,
                        Episode: episode
                    };
                })()
                """);
            var status = JsonSerializer.Deserialize<VideoStatus>(jsonResult);
            _statusErrorLogged = false;
            return status;
        }
        catch (Exception ex)
        {
            if (!_statusErrorLogged)
            {
                AppLogger.Log($"Video status JavaScript failed: {ex.Message}");
                _statusErrorLogged = true;
            }

            return null;
        }
    }

    private Task<VideoCommandResult> AdjustPlaybackRateAsync(int direction) => ExecuteAsync($$"""
        (() => {
            const rates = [0.5, 0.75, 1, 1.25, 1.5, 2];
            const videos = Array.from(document.querySelectorAll('video'));
            if (videos.length === 0) return 'NoVideoFound';

            const score = video => {
                const rect = video.getBoundingClientRect();
                const visible = rect.width > 0 && rect.height > 0 &&
                    getComputedStyle(video).visibility !== 'hidden';
                return (visible ? rect.width * rect.height : 0) +
                    (!video.paused && !video.ended ? 1000000000 : 0);
            };
            const activeVideo = videos.reduce(
                (best, current) => score(current) > score(best) ? current : best);
            const currentRate = activeVideo.playbackRate;
            let nextRate;
            if ({{direction}} > 0) {
                nextRate = rates.find(rate => rate > currentRate + 0.001) ?? rates[rates.length - 1];
            } else {
                nextRate = rates[0];
                for (const rate of rates) {
                    if (rate < currentRate - 0.001) nextRate = rate;
                }
            }

            videos.forEach(video => video.playbackRate = nextRate);
            return `Success|rate=${nextRate}|previous=${currentRate}|videos=${videos.length}`;
        })()
        """);

    private Task<VideoCommandResult> SeekAsync(double delta)
    {
        if (!double.IsFinite(delta))
        {
            return Task.FromResult(VideoCommandResult.JavascriptError);
        }

        var value = delta.ToString(CultureInfo.InvariantCulture);
        return ExecuteAsync($$"""
            (() => {
                const videos = Array.from(document.querySelectorAll('video'));
                if (videos.length === 0) return 'NoVideoFound';
                const active = videos.filter(video => !video.paused && !video.ended);
                const targets = active.length > 0 ? active : [videos.reduce((best, current) => {
                    const area = video => {
                        const rect = video.getBoundingClientRect();
                        return rect.width * rect.height;
                    };
                    return area(current) > area(best) ? current : best;
                })];
                targets.forEach(video => {
                    const duration = Number.isFinite(video.duration) ? video.duration : Number.MAX_SAFE_INTEGER;
                    video.currentTime = Math.min(duration, Math.max(0, video.currentTime + ({{value}})));
                });
                return `Success|seek={{value}}|videos=${targets.length}/${videos.length}|time=${targets[0].currentTime.toFixed(2)}`;
            })()
            """);
    }

    private async Task<VideoCommandResult> ExecuteAsync(string script)
    {
        if (webView.CoreWebView2 is null)
        {
            return VideoCommandResult.WebViewNotReady;
        }

        try
        {
            var jsonResult = await webView.CoreWebView2.ExecuteScriptAsync(script);
            var result = JsonSerializer.Deserialize<string>(jsonResult) ?? string.Empty;
            var status = result.Split('|', 2)[0];
            var commandResult = status switch
            {
                "Success" => VideoCommandResult.Success,
                "NoVideoFound" => VideoCommandResult.NoVideoFound,
                _ => VideoCommandResult.JavascriptError
            };
            AppLogger.Log($"Video command result: {commandResult}; {result}");
            return commandResult;
        }
        catch (Exception ex)
        {
            AppLogger.Log($"Video JavaScript failed: {ex.Message}");
            return VideoCommandResult.JavascriptError;
        }
    }
}
