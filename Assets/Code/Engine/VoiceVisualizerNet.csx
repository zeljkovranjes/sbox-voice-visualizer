/// <summary>
/// Host-owned networked state for the voice visualizer: syncs server settings and optional demo preview state to every
/// client. Works identically standalone (with defaults) or driven by <see cref="VoiceVisualizerSuperuserModule"/> when
/// Superuser is installed.
/// </summary>
public sealed class VoiceVisualizerNet : Component
{
	public const string ObjectName = "Voice Visualizer";

	[Sync( SyncFlags.FromHost )] public string ConfigJson { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public float DemoRemaining { get; set; }
	[Sync( SyncFlags.FromHost )] public string DemoSpeakerName { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string DemoSteamId { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public bool ManagedBySuperuser { get; set; }
	string _cachedJson;
	VoiceVisualizerConfig _cachedConfig = new VoiceVisualizerConfig();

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
		net.ApplyConfig( new VoiceVisualizerConfig() );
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
