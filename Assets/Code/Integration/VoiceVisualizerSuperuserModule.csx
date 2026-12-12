/// <summary>
/// Optional Superuser module integration for Voice Visualizer.
/// Automatically discovered by Superuser when installed (<c>TypeLibrary.GetTypes&lt;SuperuserModule&gt;()</c>), adding
/// settings, presets, permissions and commands (<c>/voicevis</c>, <c>/voicevis_style</c>, <c>/voicevis_format</c>,
/// <c>/voicevis_toggle</c>, <c>/voicevis_demo</c>), a colour setting and a look per rank. While it runs, the standalone settings page stands down.
/// Isolated in its own script file so s&amp;box skips only this file when Superuser is not installed and runs the
/// standalone visualizer unaffected.
/// </summary>
public sealed class VoiceVisualizerSuperuserModule : SuperuserModule
{
	public const string PermUse = "voicevisualizer.use";
	public const string PermManage = "voicevisualizer.manage";

	/// <summary>The menu list of ranks with their own style and colour, for the Voice Visualizer tab.</summary>
	public const string RanksList = "voicevisualizer.ranks";

	const string KeyEnabled = "voicevisualizer.enabled";
	public const string KeyStyle = "voicevisualizer.style";
	public const string KeyTint = "voicevisualizer.color";
	public const string KeyFormat = "voicevisualizer.format";
	const string KeyPosition = "voicevisualizer.position";
	const string KeyShowSelf = "voicevisualizer.show_self";
	const string KeyShowAvatars = "voicevisualizer.show_avatars";
	const string KeyWorldBars = "voicevisualizer.world_bars";
	const string KeyGlow = "voicevisualizer.glow";

	const string KeyColumns = "voicevisualizer.columns";
	const string KeyRows = "voicevisualizer.rows";
	const string KeySensitivity = "voicevisualizer.sensitivity";
	const string KeyScale = "voicevisualizer.scale";
	const string KeyHoldSeconds = "voicevisualizer.hold_seconds";
	const string KeyPeakHold = "voicevisualizer.peak_hold";

	const string KeySpatial = "voicevisualizer.spatial";
	const string KeyPhoneticVisemes = "voicevisualizer.phonetic_visemes";
	const string KeyLaughterShimmer = "voicevisualizer.laughter_shimmer";
	const string KeyMotion = "voicevisualizer.motion";
	const string KeyMicFeedback = "voicevisualizer.mic_feedback";

	public override string Id() => "voicevisualizer";
	public override string Title() => "Voice Visualizer";
	public override string Description() => "Live voice visualizer for Sandbox with 21 styles drawn from each speaker's voice.";
	public override string Author() => "chomnr";
	public override string Version() => "1.2";

	public override void Start()
	{
		Superuser.Permission( PermUse, "Use voice visualizer", "Show a visualizer card for this player while they talk, and run /voicevis. Everyone has it; deny it to a rank to hide theirs.", "player" );
		Superuser.Permission( PermManage, "Manage voice visualizer", "Change the voice visualizer's style, colour and format for everyone or one rank, toggle it, or trigger a voice preview.", "admin" );

		// Display
		Superuser.Setting( KeyEnabled, "bool", "true", 0, 0, "", "Display", "",
			"Enabled", "Show the voice visualizer HUD when players talk.", false );
		Superuser.Setting( KeyStyle, "choice", VoiceVisualizerStyles.Halftone, 0, 0,
			VoiceVisualizerStyles.ChoiceList, "Display", "",
			"Visualizer style", "Halftone, ember, bars, led, glow, needles, ribbon, bloom, strings, lens, hills, dots, tide, peaks, skyline, helix, contour, scroll, scope, phase or vu. Bars, strings, lens, hills, peaks, skyline and contour draw the lipsync spectrum; the rest draw the loudness. A rank's own value gives its members their own style.", false );
		Superuser.Setting( KeyTint, "choice", VoiceVisualizerConfig.TintNatural, 0, 0,
			VoiceVisualizerConfig.TintChoices, "Display", "",
			"Color", "Natural keeps each style's own colours; any other paints the whole visualizer in that colour. A rank's own value gives its members their own colour.", false );
		Superuser.Setting( KeyFormat, "choice", VoiceVisualizerConfig.FormatInline, 0, 0,
			"inline,full", "Display", "",
			"Card format", "Inline matches Sandbox's 230x38 row; full runs the visualizer across the whole card with the avatar and name on top of it. A rank's own value gives its members their own format.", false );
		Superuser.Setting( KeyPosition, "choice", VoiceVisualizerConfig.PositionBottomRight, 0, 0,
			"bottom-right,bottom-left,top-right,top-left", "Display", "",
			"Corner", "Screen corner where active speaker cards stack.", false );
		Superuser.Setting( KeyShowSelf, "bool", "true", 0, 0, "", "Display", "",
			"Show own voice", "Display a visualizer card while the local player is speaking.", false );
		Superuser.Setting( KeyShowAvatars, "bool", "true", 0, 0, "", "Display", "",
			"Show avatars", "Display each speaker's Steam avatar on their card.", false );
		Superuser.Setting( KeyWorldBars, "bool", "true", 0, 0, "", "Display", "",
			"World-space bars", "Project a compact distance-faded visualizer above visible remote speakers' heads.", false );
		Superuser.Setting( KeyGlow, "choice", VoiceVisualizerConfig.GlowAuto, 0, 0,
			"auto,high,low,off", "Display", "",
			"Vibrance and bloom", "Lift saturation and add a soft bloom under every visualizer style. Auto follows each player's frame rate: bloom when it's smooth, saturation only when it slows, nothing when it slows further.", false );

		// Waveform
		Superuser.Setting( KeyColumns, "integer", "28", VoiceVisualizerConfig.MinColumns, VoiceVisualizerConfig.MaxColumns, "", "Waveform", "",
			"Columns", "Number of horizontal dot or bar columns per card.", false );
		Superuser.Setting( KeySensitivity, "number", "1.4", VoiceVisualizerConfig.MinSensitivity, VoiceVisualizerConfig.MaxSensitivity, "", "Waveform", "",
			"Sensitivity", "Amplitude gain applied to incoming voice levels.", false );
		Superuser.Setting( KeyPeakHold, "bool", "true", 0, 0, "", "Waveform", "",
			"Peak hold", "Leave falling peak-hold pin-dots (halftone) or floating peak caps (bars) after loudness spikes.", false );
		Superuser.Setting( KeyRows, "integer", "8", VoiceVisualizerConfig.MinRows, VoiceVisualizerConfig.MaxRows, "", "Waveform", "",
			"Vertical rows", "Maximum mirrored dot count from bottom to top in halftone style.", true );
		Superuser.Setting( KeyScale, "number", "1.0", VoiceVisualizerConfig.MinScale, VoiceVisualizerConfig.MaxScale, "", "Waveform", "",
			"Card scale", "Overall size multiplier for speaker cards and world bars.", true );
		Superuser.Setting( KeyHoldSeconds, "number", "0.35", VoiceVisualizerConfig.MinHoldSeconds, VoiceVisualizerConfig.MaxHoldSeconds, "", "Waveform", "",
			"Hold seconds", "How long a speaker card stays visible after voice input pauses.", true );

		// Immersion
		Superuser.Setting( KeySpatial, "bool", "true", 0, 0, "", "Immersion", "",
			"Spatial proximity and pan", "Soften distant voices and gently tilt stereo columns toward the speaker's direction.", false );
		Superuser.Setting( KeyPhoneticVisemes, "bool", "true", 0, 0, "", "Immersion", "",
			"Phonetic viseme bands", "Group voiced vowels on the left and sibilant consonants on the right instead of linear viseme indices.", false );
		Superuser.Setting( KeyLaughterShimmer, "bool", "true", 0, 0, "", "Immersion", "",
			"Laughter shimmer", "Add a bright rhythmic ripple when a speaker's laughter score rises.", false );
		Superuser.Setting( KeyMotion, "bool", "true", 0, 0, "", "Immersion", "",
			"Smooth motion and reactive framing", "Slide cards in, fade them out on pause, and brighten the border and avatar frame with speech.", false );
		Superuser.Setting( KeyMicFeedback, "bool", "true", 0, 0, "", "Immersion", "",
			"Local mic feedback", "Keep your card open with a subtle breathing pulse while your push-to-talk key is held before you speak.", false );

		// Built-in density presets
		Superuser.SettingPreset( "compact", KeyColumns, "22" );
		Superuser.SettingPreset( "compact", KeyRows, "6" );
		Superuser.SettingPreset( "compact", KeyScale, "0.9" );

		Superuser.SettingPreset( "standard", KeyColumns, "28" );
		Superuser.SettingPreset( "standard", KeyRows, "8" );
		Superuser.SettingPreset( "standard", KeyScale, "1.0" );

		Superuser.SettingPreset( "studio", KeyColumns, "36" );
		Superuser.SettingPreset( "studio", KeyRows, "10" );
		Superuser.SettingPreset( "studio", KeyScale, "1.15" );

		Superuser.Command( new SuperuserCommandDescriptor( "voicevis", PermUse,
			"Show the voice visualizer's current settings and active speaker count.", SuperuserExecutionPolicy.ReadOnly ) );

		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_style", PermManage,
			"Change the voice visualizer style for everyone.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "style", "Visualizer style.", new List<string>( VoiceVisualizerStyles.ChoiceList.Split( ',' ) ) ) ) );

		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_format", PermManage,
			"Change the voice visualizer card format for everyone.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "format", "inline or full.", new List<string>( "inline,full".Split( ',' ) ) ) ) );

		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_toggle", PermManage,
			"Enable or disable the voice visualizer HUD.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Boolean( "on", "true to enable, false to disable." ) ) );

		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_demo", PermManage,
			"Run a synthetic speech preview on all clients for testing the visualizer without a microphone (0 stops it).", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Integer( "seconds", "Duration in seconds (0 to 30; default 8)." ).Between( 0, 30 ).Optional() ) );

		Superuser.MenuList( RanksList, PermManage );

		PushSettings();
	}

	/// <summary>
	/// The ranks, highest immunity first (owner on top), each with its own value of the style and colour ("" for
	/// everyone's): {"count","items":[{"rank","style","color","format"}]}.
	/// </summary>
	public override string MenuPage( Connection caller, string list, string key, string search, int page )
	{
		if ( list != RanksList ) return null;
		var host = SuperuserHost.Find( Game.ActiveScene );
		if ( host is null || host.State is null ) return null;
		var state = host.State;
		var ids = new List<string>();
		var levels = new List<int>();
		foreach ( var group in state.Data.Ranks.Groups() )
		{
			var at = 0;
			while ( at < ids.Count && (levels[at] > group.Immunity || (levels[at] == group.Immunity && string.CompareOrdinal( ids[at], group.Id ) < 0)) ) at++;
			ids.Insert( at, group.Id );
			levels.Insert( at, group.Immunity );
		}

		ids.Insert( 0, "owner" );
		var styles = state.Settings.Registry.Overrides( KeyStyle );
		var tints = state.Settings.Registry.Overrides( KeyTint );
		var formats = state.Settings.Registry.Overrides( KeyFormat );
		var items = new JsonArray();
		for ( var i = 0; i < ids.Count && i < 20; i++ )
		{
			var item = new JsonObject();
			item["rank"] = JsonValue.Create( ids[i] );
			item["style"] = JsonValue.Create( styles.ContainsKey( ids[i] ) ? styles[ids[i]] : "" );
			item["color"] = JsonValue.Create( tints.ContainsKey( ids[i] ) ? tints[ids[i]] : "" );
			item["format"] = JsonValue.Create( formats.ContainsKey( ids[i] ) ? formats[ids[i]] : "" );
			items.Add( item );
		}

		var root = new JsonObject();
		root["count"] = JsonValue.Create( items.Count );
		root["items"] = items;
		return root.ToJsonString();
	}

	public override void Stop()
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		var looks = net.GameObject.Components.Get<VoiceVisualizerLooks>();
		if ( looks is not null ) looks.Destroy();
		var disabled = net.CurrentConfig().Clone();
		disabled.Enabled = false;
		net.ManagedBySuperuser = false;
		net.StopDemo();
		net.ApplyLooks( "" );
		net.ApplyConfig( disabled );
	}

	public override void OnSettingChanged( string key )
	{
		PushSettings();
		if ( key == KeyStyle || key == KeyTint || key == KeyFormat ) Superuser.MenuChanged( RanksList );
	}

	public override void OnJoin( Connection player )
	{
		PublishLooks();
	}

	public override void OnLeave( Connection player )
	{
		PublishLooks();
	}

	public override void OnCommand( string command, Connection caller )
	{
		if ( command == "voicevis" )
		{
			RunStatus();
			return;
		}

		if ( command == "voicevis_style" )
		{
			RunChoice( caller, KeyStyle, "voicevis_style", VoiceVisualizerStyles.Normalize( Superuser.ArgText( "style" ) ), "style" );
			return;
		}

		if ( command == "voicevis_format" )
		{
			RunChoice( caller, KeyFormat, "voicevis_format", VoiceVisualizerConfig.NormalizeFormat( Superuser.ArgText( "format" ) ), "format" );
			return;
		}

		if ( command == "voicevis_toggle" )
		{
			RunToggle( caller );
			return;
		}

		if ( command == "voicevis_demo" )
		{
			RunDemo( caller );
		}
	}

	void RunStatus()
	{
		var config = ReadSettings();
		var speakers = CountActiveSpeakers( config );
		var stateText = config.Enabled ? "enabled" : "disabled";
		Superuser.Reply( $"Voice Visualizer is {stateText} ({config.Style}/{config.Format}, {config.Tint}, {config.Position}, {config.Columns}x{config.Rows}, sensitivity {config.Sensitivity:0.##}, scale {config.Scale:0.##}). Active speakers: {speakers}." );
	}

	void RunChoice( Connection caller, string key, string command, string value, string label )
	{
		var current = Superuser.SettingValue( key );
		if ( value == current )
		{
			Superuser.Refuse( "nochange", $"The voice visualizer {label} is already {value}." );
			return;
		}

		Superuser.Run( caller, $"set {key} {value}" );
		Superuser.Undo( command + " " + current );
		Superuser.Reply( $"Voice visualizer {label} set to {value}." );
	}

	void RunToggle( Connection caller )
	{
		var on = Superuser.ArgBoolean( "on" );
		var current = Superuser.SettingBool( KeyEnabled );
		if ( on == current )
		{
			Superuser.Refuse( "nochange", on ? "Voice Visualizer is already enabled." : "Voice Visualizer is already disabled." );
			return;
		}

		var value = on ? "true" : "false";
		Superuser.Run( caller, $"set {KeyEnabled} {value}" );
		Superuser.Undo( "voicevis_toggle " + (on ? "false" : "true") );
		Superuser.Reply( on ? "Voice Visualizer enabled." : "Voice Visualizer disabled." );
	}

	void RunDemo( Connection caller )
	{
		var seconds = Superuser.HasArg( "seconds" ) ? (float)Superuser.ArgInteger( "seconds" ) : 8f;
		var net = VoiceVisualizerNet.EnsureHost( Game.ActiveScene );
		if ( net is null )
		{
			Superuser.Refuse( "failed", "Voice Visualizer isn't active in this scene." );
			return;
		}

		if ( seconds <= 0f )
		{
			net.StopDemo();
			Superuser.Reply( "Stopped the voice visualizer preview." );
			return;
		}

		var label = caller is not null && !string.IsNullOrWhiteSpace( caller.DisplayName ) ? caller.DisplayName : "Voice Preview";
		var steamId = caller is not null ? caller.SteamId.ToString() : "";
		net.StartDemo( seconds, label, steamId );
		Superuser.Reply( $"Running voice visualizer preview for {seconds:0}s." );
	}

	void PushSettings()
	{
		var net = VoiceVisualizerNet.EnsureHost( Game.ActiveScene );
		if ( net is null ) return;
		net.ManagedBySuperuser = true;
		net.ApplyConfig( ReadSettings() );
		PublishLooks();
	}

	// Each player's own look from their rank, kept up to date by the looks component it creates
	static void PublishLooks()
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		var looks = net.GameObject.Components.GetOrCreate<VoiceVisualizerLooks>();
		looks.Publish();
	}

	VoiceVisualizerConfig ReadSettings()
	{
		var config = new VoiceVisualizerConfig();
		config.Enabled = Superuser.SettingBool( KeyEnabled );
		config.Style = Superuser.SettingValue( KeyStyle );
		config.Format = Superuser.SettingValue( KeyFormat );
		config.Position = Superuser.SettingValue( KeyPosition );
		config.ShowSelf = Superuser.SettingBool( KeyShowSelf );
		config.ShowAvatars = Superuser.SettingBool( KeyShowAvatars );
		config.WorldBars = Superuser.SettingBool( KeyWorldBars );
		config.Glow = Superuser.SettingValue( KeyGlow );
		config.Tint = Superuser.SettingValue( KeyTint );
		config.Columns = (int)Math.Round( Superuser.SettingNumber( KeyColumns ) );
		config.Rows = (int)Math.Round( Superuser.SettingNumber( KeyRows ) );
		config.Sensitivity = (float)Superuser.SettingNumber( KeySensitivity );
		config.Scale = (float)Superuser.SettingNumber( KeyScale );
		config.HoldSeconds = (float)Superuser.SettingNumber( KeyHoldSeconds );
		config.PeakHold = Superuser.SettingBool( KeyPeakHold );
		config.SpatialAudio = Superuser.SettingBool( KeySpatial );
		config.PhoneticVisemes = Superuser.SettingBool( KeyPhoneticVisemes );
		config.LaughterShimmer = Superuser.SettingBool( KeyLaughterShimmer );
		config.SmoothMotion = Superuser.SettingBool( KeyMotion );
		config.MicFeedback = Superuser.SettingBool( KeyMicFeedback );
		config.Clamp();
		return config;
	}

	static int CountActiveSpeakers( VoiceVisualizerConfig config )
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return 0;
		var count = 0;
		foreach ( var voice in scene.GetAllComponents<Voice>() )
		{
			if ( voice is null || !voice.IsValid() || voice.Network.Owner is null ) continue;
			if ( voice.LastPlayed.Relative < config.HoldSeconds || voice.IsRecording ) count++;
		}

		return count;
	}
}
