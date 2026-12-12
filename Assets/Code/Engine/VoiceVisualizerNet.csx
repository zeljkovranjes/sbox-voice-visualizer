/// <summary>
/// Host-owned networked state for the voice visualizer: syncs server settings and optional demo preview state to every
/// client. Standalone, the host's settings come from <c>voice-visualizer.json</c>, written when the host or a Sandbox
/// admin changes them on the <see cref="VoiceVisualizerSettingsPage"/>; with Superuser installed,
/// <see cref="VoiceVisualizerSuperuserModule"/> drives them.
/// </summary>
public sealed class VoiceVisualizerNet : Component
{
	public const string ObjectName = "Voice Visualizer";

	/// <summary>The look of a speaker who gets no visualizer card.</summary>
	public const string LookOff = "off";
	const string SavePath = "voice-visualizer.json";

	[Sync( SyncFlags.FromHost )] public string ConfigJson { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public float DemoRemaining { get; set; }
	[Sync( SyncFlags.FromHost )] public string DemoSpeakerName { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string DemoSteamId { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public bool ManagedBySuperuser { get; set; }

	/// <summary>
	/// Speakers whose style, colour or format differs from the server's (Superuser rank values): <c>steamid=style:tint:format</c>
	/// (or <see cref="LookOff"/>) entries joined by <c>;</c>. Empty when everyone uses the server's look.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public string LooksText { get; set; } = "";
	string _cachedJson;
	VoiceVisualizerConfig _cachedConfig = new VoiceVisualizerConfig();
	string _cachedLooks = "";
	Dictionary<string, string> _looks = new Dictionary<string, string>();

	public static bool IsHostMachine() => !Networking.IsActive || Networking.IsHost;

	/// <summary>Finds the active, non-destroyed voice visualizer net component in <paramref name="scene"/>.</summary>
	public static VoiceVisualizerNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<VoiceVisualizerNet>() )
		{
			if ( net.IsValid() && !net.GameObject.IsDestroyed ) return net;
		}

		return null;
	}

	/// <summary>Ensures the host's networked voice visualizer object exists in <paramref name="scene"/>.</summary>
	public static VoiceVisualizerNet EnsureHost( Scene scene )
	{
		if ( scene is null || scene.IsEditor || !IsHostMachine() ) return null;
		var existing = Find( scene );
		if ( existing is not null ) return existing;

		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		// Hidden: Sandbox's map cleanup skips hidden objects, matching Superuser.Own
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		var net = holder.Components.Create<VoiceVisualizerNet>();
		net.ApplyConfig( LoadStandalone() );
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
		return net;
	}

	/// <summary>Returns the current parsed configuration (re-parsed only when <see cref="ConfigJson"/> changes).</summary>
	public VoiceVisualizerConfig CurrentConfig()
	{
		var raw = ConfigJson ?? "";
		if ( raw != _cachedJson )
		{
			_cachedJson = raw;
			_cachedConfig = VoiceVisualizerConfig.FromJson( raw );
		}

		return _cachedConfig;
	}

	/// <summary>A speaker's own <c>style:tint:format</c>, or "" when they use the server's look.</summary>
	public string LookFor( string steamId )
	{
		var raw = LooksText ?? "";
		if ( raw != _cachedLooks )
		{
			_cachedLooks = raw;
			_looks.Clear();
			foreach ( var entry in raw.Split( ';' ) )
			{
				var split = entry.IndexOf( '=' );
				if ( split > 0 ) _looks[entry.Substring( 0, split )] = entry.Substring( split + 1 );
			}
		}

		var key = steamId ?? "";
		return _looks.ContainsKey( key ) ? _looks[key] : "";
	}

	/// <summary>Host only: publishes the speakers' own looks (see <see cref="LooksText"/>).</summary>
	public void ApplyLooks( string looks )
	{
		if ( !IsHostMachine() ) return;
		var next = looks ?? "";
		if ( next != LooksText ) LooksText = next;
	}

	/// <summary>Host only: publishes a new configuration to every client.</summary>
	public void ApplyConfig( VoiceVisualizerConfig config )
	{
		if ( !IsHostMachine() ) return;
		var next = config is null ? new VoiceVisualizerConfig() : config.Clone();
		var json = next.ToJson();
		ConfigJson = json;
		_cachedJson = json;
		_cachedConfig = next;
	}

	/// <summary>The host's saved standalone settings, or defaults when none are saved.</summary>
	static VoiceVisualizerConfig LoadStandalone()
	{
		if ( !FileSystem.Data.FileExists( SavePath ) ) return new VoiceVisualizerConfig();
		return VoiceVisualizerConfig.FromJson( FileSystem.Data.ReadAllText( SavePath ) ?? "" );
	}

	/// <summary>Host only: saves the current settings as the standalone settings.</summary>
	public void SaveStandalone()
	{
		if ( !IsHostMachine() ) return;
		FileSystem.Data.WriteAllText( SavePath, CurrentConfig().ToJson() );
	}

	/// <summary>
	/// True when <paramref name="connection"/> may change the standalone settings: the host, or a Sandbox admin
	/// (an <c>admin</c> claim in a dedicated server's <c>config/users.json</c>).
	/// </summary>
	public static bool CanManage( Connection connection )
	{
		if ( connection is null ) return !Networking.IsActive;
		return connection.IsHost || Permissions.Has( connection, Permissions.Admin );
	}

	/// <summary>Asks the host to change the style, format and on/off state; ignored unless the caller may manage.</summary>
	[Rpc.Host]
	public void RequestSettings( string style, string format, bool enabled )
	{
		if ( ManagedBySuperuser || !CanManage( Rpc.Caller ) ) return;
		var next = CurrentConfig().Clone();
		next.Style = VoiceVisualizerStyles.Normalize( style );
		next.Format = VoiceVisualizerConfig.NormalizeFormat( format );
		next.Enabled = enabled;
		ApplyConfig( next );
		SaveStandalone();
	}

	/// <summary>Asks the host for a preview of <paramref name="seconds"/> (0 stops it); ignored unless the caller may manage.</summary>
	[Rpc.Host]
	public void RequestDemo( int seconds )
	{
		if ( ManagedBySuperuser || !CanManage( Rpc.Caller ) ) return;
		var caller = Rpc.Caller;
		if ( seconds <= 0 )
		{
			StopDemo();
			return;
		}

		var name = caller is not null ? caller.DisplayName : "";
		var steamId = caller is not null ? caller.SteamId.ToString() : "";
		StartDemo( seconds, name, steamId );
	}

	/// <summary>Host only: starts a synthetic vocal preview on all clients for <paramref name="seconds"/>.</summary>
	public void StartDemo( float seconds, string speakerName, string steamId )
	{
		if ( !IsHostMachine() ) return;
		if ( seconds < 0f ) seconds = 0f;
		if ( seconds > 30f ) seconds = 30f;
		DemoRemaining = seconds;
		DemoSpeakerName = string.IsNullOrWhiteSpace( speakerName ) ? "Voice Preview" : speakerName.Trim();
		DemoSteamId = steamId ?? "";
	}
	/// <summary>Host only: stops any active synthetic vocal preview.</summary>
	public void StopDemo()
	{
		if ( !IsHostMachine() ) return;
		DemoRemaining = 0f;
	}

	protected override void OnUpdate()
	{
		if ( GameObject.IsDestroyed || !IsHostMachine() ) return;
		if ( Networking.IsActive && !GameObject.Network.Active )
		{
			GameObject.NetworkSpawn( true, null );
		}

		if ( DemoRemaining > 0f )
		{
			var next = DemoRemaining - Time.Delta;
			DemoRemaining = next <= 0f ? 0f : next;
		}
	}
}
