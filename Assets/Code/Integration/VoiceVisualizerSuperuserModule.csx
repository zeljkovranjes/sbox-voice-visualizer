/// <summary>
/// Optional Superuser module integration for Voice Visualizer.
/// Automatically discovered by Superuser when installed (<c>TypeLibrary.GetTypes&lt;SuperuserModule&gt;()</c>), adding
/// settings, presets, permissions and commands (<c>/voicevis</c>, <c>/voicevis_toggle</c>, <c>/voicevis_demo</c>).
/// Isolated in its own script file so s&amp;box skips only this file when Superuser is not installed and runs the
/// standalone visualizer unaffected.
/// </summary>
public sealed class VoiceVisualizerSuperuserModule : SuperuserModule
{
	const string PermUse = "voicevisualizer.use";
	const string PermManage = "voicevisualizer.manage";

	const string KeyEnabled = "voicevisualizer.enabled";
	const string KeyReplaceDefault = "voicevisualizer.replace_default";
	const string KeyPosition = "voicevisualizer.position";
	const string KeyShowSelf = "voicevisualizer.show_self";
	const string KeyShowAvatars = "voicevisualizer.show_avatars";
	const string KeyColumns = "voicevisualizer.columns";
	const string KeyRows = "voicevisualizer.rows";
	const string KeySensitivity = "voicevisualizer.sensitivity";
	const string KeyScale = "voicevisualizer.scale";
	const string KeyHoldSeconds = "voicevisualizer.hold_seconds";

	public override string Id() => "voicevisualizer";
	public override string Title() => "Voice Visualizer";
	public override string Description() => "Halftone dot-matrix voice activity visualizer for Sandbox.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( PermUse, "Inspect voice visualizer", "Run /voicevis to view active status and settings.", "player" );
		Superuser.Permission( PermManage, "Manage voice visualizer", "Toggle the voice visualizer or trigger a voice preview.", "admin" );

		Superuser.Setting( KeyEnabled, "bool", "true", 0, 0, "", "Display", "",
			"Enabled", "Show the halftone voice visualizer HUD when players talk.", false );
		Superuser.Setting( KeyReplaceDefault, "bool", "true", 0, 0, "", "Display", "",
			"Replace Sandbox voice HUD", "Hide Sandbox's default voice list while the visualizer is enabled.", false );
		Superuser.Setting( KeyPosition, "choice", VoiceVisualizerConfig.PositionBottomRight, 0, 0,
			"bottom-right,bottom-left,top-right,top-left", "Display", "",
			"Corner", "Screen corner where active speaker cards stack.", false );
		Superuser.Setting( KeyShowSelf, "bool", "true", 0, 0, "", "Display", "",
			"Show own voice", "Display a visualizer card while the local player is speaking.", false );
		Superuser.Setting( KeyShowAvatars, "bool", "true", 0, 0, "", "Display", "",
			"Show avatars", "Display each speaker's Steam avatar on their card.", false );

		Superuser.Setting( KeyColumns, "integer", "28", VoiceVisualizerConfig.MinColumns, VoiceVisualizerConfig.MaxColumns, "", "Waveform", "",
			"Columns", "Number of horizontal halftone dot columns per card.", false );
		Superuser.Setting( KeySensitivity, "number", "1.4", VoiceVisualizerConfig.MinSensitivity, VoiceVisualizerConfig.MaxSensitivity, "", "Waveform", "",
			"Sensitivity", "Amplitude gain applied to incoming voice levels.", false );
		Superuser.Setting( KeyRows, "integer", "8", VoiceVisualizerConfig.MinRows, VoiceVisualizerConfig.MaxRows, "", "Waveform", "",
			"Vertical rows", "Maximum mirrored dot count from bottom to top at peak volume.", true );
		Superuser.Setting( KeyScale, "number", "1.0", VoiceVisualizerConfig.MinScale, VoiceVisualizerConfig.MaxScale, "", "Waveform", "",
			"Card scale", "Overall size multiplier for speaker cards.", true );
		Superuser.Setting( KeyHoldSeconds, "number", "0.35", VoiceVisualizerConfig.MinHoldSeconds, VoiceVisualizerConfig.MaxHoldSeconds, "", "Waveform", "",
			"Hold seconds", "How long a speaker card stays visible after voice input pauses.", true );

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

		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_toggle", PermManage,
			"Enable or disable the voice visualizer HUD.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Boolean( "on", "true to enable, false to disable." ) ) );

		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_demo", PermManage,
			"Run a synthetic speech preview on all clients for testing the visualizer without a microphone (0 stops it).", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Integer( "seconds", "Duration in seconds (0 to 30; default 8)." ).Between( 0, 30 ).Optional() ) );

		PushSettings();
	}

	public override void Stop()
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		var disabled = net.CurrentConfig().Clone();
		disabled.Enabled = false;
		net.ManagedBySuperuser = false;
		net.StopDemo();
		net.ApplyConfig( disabled );
	}

	public override void OnSettingChanged( string key )
	{
		PushSettings();
	}

	public override void OnCommand( string command, Connection caller )
	{
		if ( command == "voicevis" )
		{
			RunStatus();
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
		Superuser.Reply( $"Voice Visualizer is {stateText} ({config.Position}, {config.Columns}x{config.Rows} dots, sensitivity {config.Sensitivity:0.##}, scale {config.Scale:0.##}). Active speakers: {speakers}." );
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
		ulong steamId = 0UL;
		if ( caller is not null ) steamId = caller.SteamId;
		net.StartDemo( seconds, label, steamId );
		Superuser.Reply( $"Running voice visualizer preview for {seconds:0}s." );
	}

	void PushSettings()
	{
		var net = VoiceVisualizerNet.EnsureHost( Game.ActiveScene );
		if ( net is null ) return;
		net.ManagedBySuperuser = true;
		net.ApplyConfig( ReadSettings() );
	}

	VoiceVisualizerConfig ReadSettings()
	{
		var config = new VoiceVisualizerConfig();
		config.Enabled = Superuser.SettingBool( KeyEnabled );
		config.ReplaceDefaultHud = Superuser.SettingBool( KeyReplaceDefault );
		config.Position = Superuser.SettingValue( KeyPosition );
		config.ShowSelf = Superuser.SettingBool( KeyShowSelf );
		config.ShowAvatars = Superuser.SettingBool( KeyShowAvatars );
		config.Columns = (int)Math.Round( Superuser.SettingNumber( KeyColumns ) );
		config.Rows = (int)Math.Round( Superuser.SettingNumber( KeyRows ) );
		config.Sensitivity = (float)Superuser.SettingNumber( KeySensitivity );
		config.Scale = (float)Superuser.SettingNumber( KeyScale );
		config.HoldSeconds = (float)Superuser.SettingNumber( KeyHoldSeconds );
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
			if ( voice.LastPlayed < config.HoldSeconds || voice.IsRecording ) count++;
		}

		return count;
	}
}
