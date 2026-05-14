using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using DiscordBot.Interfaces;
using DiscordBot.Services;
using DotNetEnv;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DiscordBot;

public class Program
{
    private IServiceProvider? _services;

    public static async Task Main()
    {
        var program = new Program();
        await program.RunAsync();
    }

    private async Task RunAsync()
    {
        var exeDir = AppContext.BaseDirectory;
        var envPath = Path.Combine(exeDir, ".env");

        Console.WriteLine($"Попытка загрузки .env из: {envPath}");

        if (!File.Exists(envPath))
        {
            Console.WriteLine("Файл .env не найден!");
        }
        else
        {
            Env.Load(envPath);
            Console.WriteLine("Файл .env загружен.");
        }
        
        _services = ConfigureServices();

        var client = _services.GetRequiredService<DiscordSocketClient>();
        _services.GetRequiredService<LoggingService>();

        var interactionHandler = _services.GetRequiredService<InteractionHandler>();
        await interactionHandler.InitializeAsync();

        var token = Environment.GetEnvironmentVariable("DISCORD_TOKEN");

        if (string.IsNullOrWhiteSpace(token))
        {
            Console.WriteLine("Ошибка: DISCORD_TOKEN не найден. Проверьте .env файл.");
            return;
        }

        await client.LoginAsync(TokenType.Bot, token);
        await client.StartAsync();

        await Task.Delay(Timeout.Infinite);
    }

    private static IServiceProvider ConfigureServices()
    {
        return new ServiceCollection()
            .AddLogging(config =>
            {
                config.SetMinimumLevel(LogLevel.Debug);
                config.AddConsole();
            })
            .AddSingleton(new DiscordSocketClient(new DiscordSocketConfig
            {
                GatewayIntents = GatewayIntents.AllUnprivileged | GatewayIntents.MessageContent | GatewayIntents.GuildVoiceStates
            }))
            .AddSingleton(x =>
            {
                var client = x.GetRequiredService<DiscordSocketClient>();
                return new InteractionService(client);
            })
            .AddSingleton<LoggingService>()
            .AddSingleton<InteractionHandler>()
            .AddSingleton<IAudioService, AudioService>()
            .BuildServiceProvider();
    }
}