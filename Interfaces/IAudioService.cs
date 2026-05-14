using Discord.WebSocket;

namespace DiscordBot.Interfaces;

public interface IAudioService
{
    Task PlayAsync(SocketGuild guild, SocketVoiceChannel channel, string url);
    Task StopAsync();
    Task SkipAsync();
    Task ClearQueueAsync();
    IReadOnlyCollection<string> GetQueue();
}