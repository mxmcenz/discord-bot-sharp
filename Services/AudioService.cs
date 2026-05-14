using System.Collections.Concurrent;
using System.Diagnostics;
using Discord.Audio;
using Discord.WebSocket;
using DiscordBot.Interfaces;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;

namespace DiscordBot.Services;

public class AudioService(ILogger<AudioService> logger) : IAudioService
{
    private readonly ConcurrentQueue<string> _queue = new();
    private int _isPlaying;
    private IAudioClient? _audioClient;
    private CancellationTokenSource? _playbackCts;

    public async Task PlayAsync(SocketGuild guild, SocketVoiceChannel channel, string url)
    {
        url = NormalizeYouTubeUrl(url);
        _queue.Enqueue(url);

        if (Interlocked.CompareExchange(ref _isPlaying, 1, 0) == 1)
            return;

        _playbackCts = new CancellationTokenSource();
        _audioClient = await channel.ConnectAsync();

        _ = Task.Run(async () =>
        {
            try
            {
                while (_queue.TryDequeue(out var current))
                {
                    try
                    {
                        await PlayTrackAsync(current, _playbackCts.Token);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "[Audio] Ошибка воспроизведения трека {Track}", current);
                    }
                }
            }
            finally
            {
                if (_audioClient != null)
                {
                    await _audioClient.StopAsync();
                    _audioClient = null;
                }

                _playbackCts?.Dispose();
                _playbackCts = null;
                Interlocked.Exchange(ref _isPlaying, 0);
            }
        });
    }

    public Task SkipAsync()
    {
        _playbackCts?.Cancel();
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        _playbackCts?.Cancel();
        while (_queue.TryDequeue(out _))
        {
        }

        return Task.CompletedTask;
    }

    public Task ClearQueueAsync()
    {
        while (_queue.TryDequeue(out _))
        {
        }

        return Task.CompletedTask;
    }

    public IReadOnlyCollection<string> GetQueue() => _queue.ToArray();

    private async Task PlayTrackAsync(string url, CancellationToken ct)
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.mp3");

        try
        {
            await DownloadAsync(url, tempFile, ct);

            using var ffmpeg = CreateFfmpegProcess(tempFile);
            await using var discord = _audioClient!.CreateDirectPCMStream(AudioApplication.Music);

            try
            {
                logger.LogInformation("[Audio] Воспроизведение трека {Track}", url);
                await ffmpeg.StandardOutput.BaseStream.CopyToAsync(discord, ct);
                await discord.FlushAsync(ct);
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("[Audio] Трек {Track} был пропущен/отменён", url);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[Audio] Ошибка при копировании потока трека {Track}", url);
            }
            finally
            {
                try
                {
                    await ffmpeg.WaitForExitAsync(ct);
                }
                catch (OperationCanceledException)
                {
                }
            }
        }
        finally
        {
            try
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                    logger.LogDebug("[Audio] Temp файл {File} удалён", tempFile);
                }
            }
            catch (IOException ex)
            {
                logger.LogWarning(ex, "[Audio] Не удалось удалить temp файл {File} — возможно ещё используется", tempFile);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[Audio] Неизвестная ошибка при удалении temp файла {File}", tempFile);
            }
        }
    }

    private async Task DownloadAsync(string url, string outputPath, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "yt-dlp",
            Arguments = $"--extract-audio --audio-format mp3 --extractor-args \"youtube:player_client=android\" -o \"{outputPath}\" {url}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi) ?? throw new Exception("yt-dlp не запустился");
        await process.WaitForExitAsync(ct);

        if (process.ExitCode != 0)
            throw new Exception("yt-dlp завершился с ошибкой");
    }

    private Process CreateFfmpegProcess(string path)
    {
        return Process.Start(new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = $"-hide_banner -loglevel panic -i \"{path}\" -ac 2 -f s16le -ar 48000 pipe:1",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        })!;
    }

    private string NormalizeYouTubeUrl(string input)
    {
        if (!Uri.TryCreate(input, UriKind.Absolute, out var uri))
            throw new ArgumentException("Некорректный URL");

        var host = uri.Host.ToLowerInvariant();

        if (!host.Contains("youtube.com") &&
            !host.Contains("youtu.be") &&
            !host.Contains("music.youtube.com"))
            throw new ArgumentException("Это не YouTube ссылка");

        if (host.Contains("youtu.be"))
        {
            var id = uri.AbsolutePath.Trim('/');
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Не найден videoId");

            return $"https://www.youtube.com/watch?v={id}";
        }

        var query = QueryHelpers.ParseQuery(uri.Query);

        if (!query.TryGetValue("v", out var videoId) || string.IsNullOrWhiteSpace(videoId))
            throw new ArgumentException("Не найден параметр v");

        return $"https://www.youtube.com/watch?v={videoId}";
    }
}