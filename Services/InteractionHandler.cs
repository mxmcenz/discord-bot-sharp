using System.Reflection;
using Discord.Interactions;
using Discord.WebSocket;

namespace DiscordBot.Services;

public class InteractionHandler(DiscordSocketClient client, InteractionService interactions, IServiceProvider services)
{
    public async Task InitializeAsync()
    {
        client.InteractionCreated += HandleInteractionAsync;
        client.Ready += OnReadyAsync;

        await interactions.AddModulesAsync(Assembly.GetEntryAssembly(), services);
    }

    private async Task HandleInteractionAsync(SocketInteraction interaction)
    {
        var context = new SocketInteractionContext(client, interaction);
        await interactions.ExecuteCommandAsync(context, services);
    }

    private async Task OnReadyAsync()
    {
        var guildId = client.Guilds.First().Id;
        await interactions.RegisterCommandsToGuildAsync(guildId);
    }
}