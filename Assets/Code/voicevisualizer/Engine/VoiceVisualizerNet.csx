/// <summary>
/// The visualizer's settings for everyone on the server, owned by the host: it sends them to every player, late ones
/// included, takes changes from the server's owner only, and keeps style, format and on/off in
/// <c>voice-visualizer.json</c>. With Superuser, <c>VoiceVisualizerSuperuserModule</c> adds its options and the looks of
/// single players and ranks.
/// </summary>
public sealed class VoiceVisualizerNet : Component
{
	public const string ObjectName = "Voice Visualizer";

	/// <summary>The look of someone who gets no card.</summary>
	public const string LookOff = "off";
	const string SavePath = "voice-visualizer.json";
	const float LongestPreview = 30f;

	[Sync( SyncFlags.FromHost )] public string ConfigJson { get; set; } = "";

	/// <summary>
	/// Players who don't use the server's look: <c>steamid=style:colour</c> (empty parts follow the server's) or
	/// <c>steamid=off</c>, joined by <c>;</c>.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public string LooksText { get; set; } = "";

	string _parsedJson;
	VoiceVisualizerConfig _config = new VoiceVisualizerConfig();
	string _parsedLooks = "";
	Dictionary<string, string> _lookTexts = new Dictionary<string, string>();
	// Of those who have talked, null for someone without a card
	Dictionary<string, VoiceVisualizerConfig> _looks = new Dictionary<string, VoiceVisualizerConfig>();

	// The host's own settings, and what Superuser sets over them
	VoiceVisualizerConfig _own;
	VoiceVisualizerConfig _options;
	float _previewUntil;
	float _askedAt = -100f;

	/// <summary>On this player's machine: the host said they may change the settings.</summary>
	public bool MayChange { get; private set; }
	public string PreviewName { get; private set; } = "";
	public string PreviewSteamId { get; private set; } = "";
	public float PreviewLeft => MathF.Max( 0f, _previewUntil - RealTime.Now );

	public static bool IsHostMachine() => !Networking.IsActive || Networking.IsHost;

	public static VoiceVisualizerNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<VoiceVisualizerNet>() )
		{
			if ( net.IsValid() && !net.GameObject.IsDestroyed ) return net;
		}

		return null;
	}

	/// <summary>Host only: makes the networked object if the scene has none.</summary>
	public static VoiceVisualizerNet EnsureHost( Scene scene )
	{
		if ( scene is null || scene.IsEditor || !IsHostMachine() ) return null;
		var existing = Find( scene );
		if ( existing is not null )
		{
			// Made before the server was open to others
			if ( Networking.IsActive && !existing.GameObject.Network.Active ) existing.GameObject.NetworkSpawn( true, null );
			return existing;
		}

		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		// Sandbox's map cleanup leaves hidden objects alone
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		var net = holder.Components.Create<VoiceVisualizerNet>();
		net.Publish();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
		return net;
	}

	/// <summary>The server's settings.</summary>
	public VoiceVisualizerConfig CurrentConfig()
	{
		var json = ConfigJson ?? "";
		if ( json == _parsedJson ) return _config;
		_parsedJson = json;
		_config = VoiceVisualizerConfig.FromJson( json );
		_parsedLooks = null;
		return _config;
	}

	/// <summary>The settings for one player's card: the server's with their own look over them, or null for no card.</summary>
	public VoiceVisualizerConfig ConfigFor( string steamId )
	{
		var server = CurrentConfig();
		var text = LooksText ?? "";
		if ( text != _parsedLooks )
		{
			_parsedLooks = text;
			_looks.Clear();
			_lookTexts.Clear();
			foreach ( var entry in text.Split( ';' ) )
			{
				var at = entry.IndexOf( '=' );
				if ( at > 0 ) _lookTexts[entry.Substring( 0, at )] = entry.Substring( at + 1 );
			}
		}

		if ( !_lookTexts.ContainsKey( steamId ) ) return server;
		if ( !_looks.ContainsKey( steamId ) ) _looks[steamId] = Dressed( server, _lookTexts[steamId] );
		return _looks[steamId];
	}

	static VoiceVisualizerConfig Dressed( VoiceVisualizerConfig server, string look )
	{
		if ( look == LookOff ) return null;
		var parts = look.Split( ':' );
		var config = server.Clone();
		if ( parts[0] != "" ) config.Style = parts[0];
		if ( parts.Length > 1 && parts[1] != "" ) config.Tint = parts[1];
		config.Clamp();
		return config;
	}

	// ---- The host

	VoiceVisualizerConfig Own()
	{
		if ( _own is not null ) return _own;
		// A new host goes on with what everyone sees; the first one reads the file
		if ( !string.IsNullOrEmpty( ConfigJson ) ) _own = VoiceVisualizerConfig.FromJson( ConfigJson );
		else if ( FileSystem.Data.FileExists( SavePath ) ) _own = VoiceVisualizerConfig.FromJson( FileSystem.Data.ReadAllText( SavePath ) ?? "" );
		else _own = new VoiceVisualizerConfig();
		return _own;
	}

	/// <summary>Host only: the options Superuser sets; null goes back to the host's own.</summary>
	public void SetOptions( VoiceVisualizerConfig options )
	{
		if ( !IsHostMachine() ) return;
		_options = options;
		Publish();
	}

	/// <summary>Host only: see <see cref="LooksText"/>.</summary>
	public void SetLooks( string looks )
	{
		if ( IsHostMachine() && looks != LooksText ) LooksText = looks;
	}

	public void SetStyle( string style )
	{
		if ( !IsHostMachine() ) return;
		Own().Style = VoiceVisualizerStyles.Normalize( style );
		Save();
	}

	public void SetFormat( string format )
	{
		if ( !IsHostMachine() ) return;
		Own().Format = VoiceVisualizerConfig.NormalizeFormat( format );
		Save();
	}

	public void SetEnabled( bool on )
	{
		if ( !IsHostMachine() ) return;
		Own().Enabled = on;
		Save();
	}

	void Save()
	{
		FileSystem.Data.WriteAllText( SavePath, Own().ToJson() );
		Publish();
	}

	void Publish()
	{
		var own = Own();
		var next = (_options ?? own).Clone();
		next.Style = own.Style;
		next.Format = own.Format;
		next.Enabled = own.Enabled;
		var json = next.ToJson();
		if ( json != ConfigJson ) ConfigJson = json;
	}

	// ---- Requests from players. The host decides from the connection, never from what the player's machine says

	[Rpc.Host]
	public void RequestStyle( string style )
	{
		if ( VoiceVisualizerStyles.IsKnown( style ) && VoiceVisualizerOwner.IsOwner( Rpc.Caller ) ) SetStyle( style );
	}

	[Rpc.Host]
	public void RequestFormat( string format )
	{
		if ( VoiceVisualizerOwner.IsOwner( Rpc.Caller ) ) SetFormat( format );
	}

	[Rpc.Host]
	public void RequestEnabled( bool on )
	{
		if ( VoiceVisualizerOwner.IsOwner( Rpc.Caller ) ) SetEnabled( on );
	}

	[Rpc.Host]
	public void RequestPreview( int seconds )
	{
		var caller = Rpc.Caller;
		if ( !VoiceVisualizerOwner.IsOwner( caller ) ) return;
		StartPreview( seconds, caller is not null ? caller.DisplayName : "", caller is not null ? caller.SteamId.ToString() : "" );
	}

	/// <summary>Asks the host whether this player may change the settings; the answer is <see cref="MayChange"/>.</summary>
	public void AskMayChange()
	{
		if ( IsHostMachine() )
		{
			MayChange = VoiceVisualizerOwner.IsOwner( Connection.Local );
			return;
		}

		if ( RealTime.Now - _askedAt < 2f ) return;
		_askedAt = RealTime.Now;
		RequestMayChange();
	}

	[Rpc.Host]
	void RequestMayChange()
	{
		var caller = Rpc.Caller;
		if ( caller is null ) return;
		var may = VoiceVisualizerOwner.IsOwner( caller );
		using ( Rpc.FilterInclude( caller ) ) TellMayChange( may );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	void TellMayChange( bool may )
	{
		MayChange = may;
	}

	/// <summary>Host only: a sample voice on everyone's screen for that many seconds; 0 stops it.</summary>
	public void StartPreview( float seconds, string name, string steamId )
	{
		if ( IsHostMachine() ) ShowPreview( Math.Clamp( seconds, 0f, LongestPreview ), string.IsNullOrWhiteSpace( name ) ? "Voice preview" : name, steamId ?? "" );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	void ShowPreview( float seconds, string name, string steamId ) => PreviewHere( seconds, name, steamId );

	/// <summary>The sample voice on this machine only.</summary>
	public void PreviewHere( float seconds, string name, string steamId )
	{
		_previewUntil = RealTime.Now + seconds;
		PreviewName = name;
		PreviewSteamId = steamId;
	}
}
