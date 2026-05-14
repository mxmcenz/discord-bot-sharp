using DiscordBot.Models.Enums;

namespace DiscordBot.Interfaces;

public interface IUserFactionService
{
    Task<Faction?> GetFactionAsync(ulong userId);
    Task<bool> TrySetFactionAsync(ulong userId, Faction faction);
}