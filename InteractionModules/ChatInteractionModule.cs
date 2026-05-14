using Discord;
using Discord.Interactions;

namespace DiscordBot.InteractionModules;

public class ChatInteractionModule : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("clear", "Очистка чата до 100 сообщений")]
    public async Task Clear(int amount)
    {
        if (amount is < 1 or > 100)
        {
            await RespondAsync("Можно удалить от 1 до 100 сообщений", ephemeral: true);
            return;
        }

        if (Context.Channel is not ITextChannel textChannel)
        {
            await RespondAsync("Это не текстовый канал", ephemeral: true);
            return;
        }

        var messages = (await Context.Channel.GetMessagesAsync(amount).FlattenAsync()).ToList();

        await textChannel.DeleteMessagesAsync(messages);
        await RespondAsync($"Удалено сообщений [{messages.Count}]", ephemeral: true);
    }
}