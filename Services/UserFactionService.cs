using DiscordBot.Interfaces;
using DiscordBot.Models.Enums;

namespace DiscordBot.Services;

public class UserFactionService : IUserFactionService
{
    private readonly Dictionary<ulong, Faction> _storage = new();

    public Task<Faction?> GetFactionAsync(ulong userId) => _storage.TryGetValue(userId, out var faction)
        ? Task.FromResult<Faction?>(faction)
        : Task.FromResult<Faction?>(null);

    public Task<bool> TrySetFactionAsync(ulong userId, Faction faction)
    {
        if (_storage.ContainsKey(userId))
            return Task.FromResult(false);

        _storage[userId] = faction;
        return Task.FromResult(true);
    }
}