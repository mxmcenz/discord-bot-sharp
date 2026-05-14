using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace DiscordBot.InteractionModules;

[Group("role", "Управление ролями")]
public class RoleInteractionModule : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("create", "Создать роль")]
    public async Task Create(string roleName, string roleColor)
    {
        var color = ParseHexColor(roleColor);

        await Context.Guild.CreateRoleAsync(name: roleName, color: color);

        await RespondAsync($"Создана роль `{roleName}`", ephemeral: true);
    }

    [SlashCommand("get", "Информация о роли")]
    public async Task Get(SocketRole role)
    {
        await RespondAsync($"""
                            Роль - {role.Name}
                            ID - {role.Id}
                            Цвет - {role.Color}
                            Кол-во участников - {role.Members.Count()}
                            """, ephemeral: true);
    }

    [SlashCommand("update", "Обновить роль")]
    public async Task Update(SocketRole role, string roleName, string? roleColor = null)
    {
        var color = ParseHexColor(roleColor);

        await role.ModifyAsync(x =>
        {
            x.Name = roleName;
            x.Color = color;
        });

        await RespondAsync("Роль обновлена", ephemeral: true);
    }

    [SlashCommand("delete", "Удалить роль")]
    public async Task Delete(SocketRole role)
    {
        await role.DeleteAsync();
        await RespondAsync($"Роль '{role.Name}' удалена", ephemeral: true);
    }

    private static Color ParseHexColor(string? hexColor)
    {
        if (string.IsNullOrWhiteSpace(hexColor))
            return Color.Default;

        hexColor = hexColor.TrimStart('#');
        return uint.TryParse(hexColor, System.Globalization.NumberStyles.HexNumber, null, out var rgb)
            ? new Color(rgb)
            : Color.Default;
    }
}