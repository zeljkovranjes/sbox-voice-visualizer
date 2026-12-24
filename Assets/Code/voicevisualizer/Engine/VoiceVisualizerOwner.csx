/// <summary>
/// Who may change the visualizer for everyone: the server's owner. In a game a player hosts that is the host. On a
/// dedicated server it is an owner in Superuser, or without Superuser a player with Sandbox's <c>admin</c> claim in the
/// server's <c>config/users.json</c>.
/// </summary>
public static class VoiceVisualizerOwner
{
	/// <summary>Host only: every change from a player is checked here.</summary>
	public static bool IsOwner( Connection player )
	{
		if ( player is null ) return !Networking.IsActive;
		if ( player.IsHost ) return true;
		// Superuser is optional: these lines only run where it is installed
		if ( TypeLibrary.GetType( "Superuser" ) is not null && Superuser.IsReady() ) return Superuser.RankOf( player.SteamId.ToString() ) == "owner";
		return Networking.IsDedicatedServer && Permissions.Has( player, Permissions.Admin );
	}
}
