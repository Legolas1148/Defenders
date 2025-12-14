using Photon.Realtime;

public static class NetRoles
{
    public const string Interceptor = "INT";
    public const string Guardian = "GRD";
}

public static class NetRoleUtility
{
    public static string GetRole(Player player)
    {
        if (player != null && player.CustomProperties != null && player.CustomProperties.TryGetValue(NetKeys.ROLE, out var raw))
        {
            return raw as string ?? raw?.ToString() ?? NetRoles.Interceptor;
        }

        return NetRoles.Interceptor;
    }

    public static bool IsInterceptor(Player player) => string.Equals(GetRole(player), NetRoles.Interceptor, System.StringComparison.OrdinalIgnoreCase);

    public static bool IsGuardian(Player player) => string.Equals(GetRole(player), NetRoles.Guardian, System.StringComparison.OrdinalIgnoreCase);
}
