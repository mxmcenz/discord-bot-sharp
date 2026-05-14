using Discord.Interactions;
using Discord.WebSocket;
using DiscordBot.Interfaces;

namespace DiscordBot.InteractionModules;

public class ChannelInteractionModule(IAudioService audioService) : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("leave", "Покидает голосовой канал")]
    public async Task LeaveVoiceChannel()
    {
        var botUser = Context.Guild.CurrentUser;
        var botChannel = botUser.VoiceChannel;
        if (botChannel is null)
        {
            await RespondAsync("Я не подключен ни к одному голосовому каналу!", ephemeral: true);
            return;
        }

        await botChannel.DisconnectAsync();
        await RespondAsync("Покидаю канал!", ephemeral: true);
    }

    [SlashCommand("play", "Проигрывает аудио с YouTube")]
    public async Task PlayYouTube([Summary("url", "Ссылка на видео")] string url)
    {
        var user = (SocketGuildUser)Context.User;
        var channel = user.VoiceChannel;
        if (channel is null)
        {
            await RespondAsync("Вы должны быть в голосовом канале!", ephemeral: true);
            return;
        }

        await RespondAsync($"Добавляю в очередь: {url}");
        await audioService.PlayAsync(Context.Guild, channel, url);
    }

    [SlashCommand("stop", "Останавливает воспроизведение")]
    public async Task Stop()
    {
        await audioService.StopAsync();
        await RespondAsync("Остановка воспроизведения и очистка очереди", ephemeral: true);
    }

    [SlashCommand("skip", "Пропускает текущий трек")]
    public async Task Skip()
    {
        await audioService.SkipAsync();
        await RespondAsync("Пропускаю текущий трек", ephemeral: true);
    }

    [SlashCommand("queue", "Показывает текущую очередь")]
    public async Task Queue()
    {
        var queue = audioService.GetQueue();
        if (queue.Count == 0)
        {
            await RespondAsync("Очередь пуста", ephemeral: true);
            return;
        }

        var list = string.Join("\n", queue.Select((url, i) => $"{i + 1}. {url}"));
        await RespondAsync($"Текущая очередь:\n{list}", ephemeral: true);
    }

    [SlashCommand("clear-queue", "Очищает очередь треков")]
    public async Task ClearQueue()
    {
        await audioService.ClearQueueAsync();
        await RespondAsync("Очередь очищена", ephemeral: true);
    }
}