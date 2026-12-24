using System.Text.Json.Nodes;

/// <summary>
/// The visualizer's part that needs Superuser, off until an owner turns it on under Modules: options for the whole
/// server, commands, and looks of their own for single players and ranks (<see cref="VoiceVisualizerLooksPanel"/>).
/// Style, format and on/off stay with <see cref="VoiceVisualizerNet"/>, the same with and without Superuser. Without
/// Superuser s&amp;box skips this folder and runs the rest.
/// </summary>
public sealed class VoiceVisualizerSuperuserModule : SuperuserModule
{
	public const string PermUse = "voicevisualizer.use";
	public const string PermManage = "voicevisualizer.manage";
	const string PermSeeHidden = "admin.vanish";
	const string File = "looks";
	const int MostLooks = 200;
	const float CheckSeconds = 5f;

	const string KeyPosition = "voicevisualizer.position";
	const string KeyShowSelf = "voicevisualizer.show_self";
	const string KeyShowAvatars = "voicevisualizer.show_avatars";
	const string KeyWorldBars = "voicevisualizer.world_bars";
	const string KeyGlow = "voicevisualizer.glow";
	const string KeySensitivity = "voicevisualizer.sensitivity";
	const string KeyScale = "voicevisualizer.scale";
	const string KeyHoldSeconds = "voicevisualizer.hold_seconds";
	const string KeyPeakHold = "voicevisualizer.peak_hold";
	const string KeyColumns = "voicevisualizer.columns";
	const string KeyRows = "voicevisualizer.rows";
	const string KeySpatial = "voicevisualizer.spatial";
	const string KeyPhonetic = "voicevisualizer.phonetic_visemes";
	const string KeyLaughter = "voicevisualizer.laughter_shimmer";
	const string KeyMotion = "voicevisualizer.motion";
	const string KeyMic = "voicevisualizer.mic_feedback";

	// By whose they are
	Dictionary<string, VoiceVisualizerLook> _looks = new Dictionary<string, VoiceVisualizerLook>();
	// Vanished when last known, for while only staff who may see them are on
	HashSet<string> _hidden = new HashSet<string>();
	float _checkAt;

	public override string Id() => "voicevisualizer";
	public override string Title() => "Voice Visualizer";
	public override string Description() => "Give players and ranks their own voice visualizer and colour.";
	public override string Author() => "chomnr";
	public override string Version() => "1.3.0";
	public override int ApiVersion() => 1;
	public override string Permissions() => "voicevisualizer.use,voicevisualizer.manage";

	public override void Start()
	{
		Superuser.Permission( PermUse, "Have a voice card", "Show this player's voice visualizer when they talk. Take it from a rank to hide theirs.", "player" );
		Superuser.Permission( PermManage, "Manage the voice visualizer", "Give players and ranks their own style and colour, and run its commands. Owners always can.", "" );

		Superuser.Setting( SuperuserSettingDescriptor.Boolean( KeyWorldBars, "Bars over heads", true ).Describe( "Show the voice above a talking player's head too. Off leaves only the cards in the corner." ).Group( "Cards" ) );
		Superuser.Setting( SuperuserSettingDescriptor.Choice( KeyPosition, "Corner", "bottom-right", new List<string> { "bottom-right", "bottom-left", "top-right", "top-left" } )
			.Describe( "Where the cards of those talking stack up." ).Group( "Cards" ) );
		Superuser.Setting( SuperuserSettingDescriptor.Boolean( KeyShowSelf, "Show own voice", true ).Describe( "Players see their own card while they talk." ).Group( "Cards" ) );
		Superuser.Setting( SuperuserSettingDescriptor.Boolean( KeyShowAvatars, "Show avatars", true ).Describe( "Each card starts with the speaker's Steam avatar." ).Group( "Cards" ) );
		Superuser.Setting( SuperuserSettingDescriptor.Number( KeyScale, "Card size", VoiceVisualizerConfig.DefaultScale, VoiceVisualizerConfig.MinScale, VoiceVisualizerConfig.MaxScale )
			.Describe( "1 is the size of Sandbox's own voice row." ).Group( "Cards" ) );
		Superuser.Setting( SuperuserSettingDescriptor.Number( KeySensitivity, "Sensitivity", VoiceVisualizerConfig.DefaultSensitivity, VoiceVisualizerConfig.MinSensitivity, VoiceVisualizerConfig.MaxSensitivity )
			.Describe( "The visualizer already adapts to quiet and loud voices; higher draws everyone larger." ).Group( "Drawing" ) );
		Superuser.Setting( SuperuserSettingDescriptor.Choice( KeyGlow, "Bloom", VoiceVisualizerConfig.GlowAuto, new List<string> { "auto", "on", "off" } )
			.Describe( "A soft glow under the drawing. Auto turns it off for a player whose frame rate is low." ).Group( "Drawing" ) );
		Superuser.Setting( SuperuserSettingDescriptor.Boolean( KeyPeakHold, "Recent peaks", true ).Describe( "Dots, segments and waves reach on to the last peak." ).Group( "Drawing" ) );
		Superuser.Setting( SuperuserSettingDescriptor.Integer( KeyColumns, "Columns", VoiceVisualizerConfig.DefaultColumns, VoiceVisualizerConfig.MinColumns, VoiceVisualizerConfig.MaxColumns )
			.Describe( "How many bars an inline card has, about." ).Group( "Drawing" ).Advanced() );
		Superuser.Setting( SuperuserSettingDescriptor.Integer( KeyRows, "Dot rows", VoiceVisualizerConfig.DefaultRows, VoiceVisualizerConfig.MinRows, VoiceVisualizerConfig.MaxRows )
			.Describe( "How many rows of dots halftone and ember have, about." ).Group( "Drawing" ).Advanced() );
		Superuser.Setting( SuperuserSettingDescriptor.Number( KeyHoldSeconds, "Stay after speech", VoiceVisualizerConfig.DefaultHoldSeconds, VoiceVisualizerConfig.MinHoldSeconds, VoiceVisualizerConfig.MaxHoldSeconds )
			.Describe( "Seconds a card stays when its speaker pauses." ).Group( "Cards" ).Advanced() );
		Superuser.Setting( SuperuserSettingDescriptor.Boolean( KeyMotion, "Motion", true ).Describe( "Cards slide in, fade out and light up with the voice." ).Group( "Cards" ).Advanced() );
		Superuser.Setting( SuperuserSettingDescriptor.Boolean( KeyMic, "Open microphone", true ).Describe( "Your card opens while you hold push to talk, before a word." ).Group( "Cards" ).Advanced() );
		Superuser.Setting( SuperuserSettingDescriptor.Boolean( KeySpatial, "Distance and direction", true ).Describe( "In a game whose voices come from the players, far ones are drawn smaller." ).Group( "Drawing" ).Advanced() );
		Superuser.Setting( SuperuserSettingDescriptor.Boolean( KeyPhonetic, "Vowels left, hisses right", true ).Describe( "The order of the lipsync bands." ).Group( "Drawing" ).Advanced() );
		Superuser.Setting( SuperuserSettingDescriptor.Boolean( KeyLaughter, "Laughter shimmer", true ).Describe( "A laughing voice is drawn brighter." ).Group( "Drawing" ).Advanced() );

		Superuser.Command( new SuperuserCommandDescriptor( "voicevis", PermUse, "What the voice visualizer is set to.", SuperuserExecutionPolicy.ReadOnly ) );
		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_style", PermManage, "Change the voice visualizer's style for everyone.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "style", "The style.", Styles() ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_format", PermManage, "Draw beside the name (inline) or across the whole card (full).", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "format", "inline or full.", new List<string> { "inline", "full" } ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_toggle", PermManage, "Turn the voice visualizer on or off.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Boolean( "on", "true or false." ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_demo", PermManage, "Play a sample voice on everyone's screen.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Integer( "seconds", "0 to 30; 0 stops it. 8 when left out." ).Between( 0, 30 ).Optional() ) );
		Superuser.Command( new SuperuserCommandDescriptor( "voicevis_player", PermManage, "Give a player their own voice visualizer.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "player", "Whose.", SuperuserTargetPolicy.AnyPlayer ) )
			.Argument( SuperuserArgumentDescriptor.Choice( "style", "The style, or default for the server's.", Choices() ) )
			.Argument( SuperuserArgumentDescriptor.Text( "color", "A colour name or #hex; natural or left out keeps the style's own." ).Optional() ) );

		Superuser.Route( "looks", PermManage, 0, 120 );
		Superuser.Route( "set", PermManage, 120, 240 );
		Superuser.SettingsPanel( "VoiceVisualizerLooksPanel", PermManage );
		Load();
		PushOptions();
		PublishLooks();
	}

	public override void Stop()
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		net.SetLooks( "" );
		net.SetOptions( null );
	}

	static List<string> Styles() => new List<string>( VoiceVisualizerStyles.ChoiceList.Split( ',' ) );

	static List<string> Choices()
	{
		var choices = Styles();
		choices.Insert( 0, "default" );
		return choices;
	}

	// ---- Options

	public override void OnSettingChanged( string key ) => PushOptions();

	void PushOptions()
	{
		var net = VoiceVisualizerNet.EnsureHost( Game.ActiveScene );
		if ( net is null ) return;
		var options = new VoiceVisualizerConfig();
		options.Position = Superuser.SettingValue( KeyPosition );
		options.ShowSelf = Superuser.SettingBool( KeyShowSelf );
		options.ShowAvatars = Superuser.SettingBool( KeyShowAvatars );
		options.WorldBars = Superuser.SettingBool( KeyWorldBars );
		options.Glow = Superuser.SettingValue( KeyGlow );
		options.Columns = (int)Superuser.SettingNumber( KeyColumns );
		options.Rows = (int)Superuser.SettingNumber( KeyRows );
		options.Sensitivity = (float)Superuser.SettingNumber( KeySensitivity );
		options.Scale = (float)Superuser.SettingNumber( KeyScale );
		options.HoldSeconds = (float)Superuser.SettingNumber( KeyHoldSeconds );
		options.PeakHold = Superuser.SettingBool( KeyPeakHold );
		options.SpatialAudio = Superuser.SettingBool( KeySpatial );
		options.PhoneticVisemes = Superuser.SettingBool( KeyPhonetic );
		options.LaughterShimmer = Superuser.SettingBool( KeyLaughter );
		options.SmoothMotion = Superuser.SettingBool( KeyMotion );
		options.MicFeedback = Superuser.SettingBool( KeyMic );
		net.SetOptions( options );
	}

	// ---- Looks

	public override void OnJoin( Connection player ) => PublishLooks();
	public override void OnLeave( Connection player ) => PublishLooks();
	public override void OnRankChanged( string steamId ) => PublishLooks();

	public override void OnVanish( string steamId, bool hidden )
	{
		if ( hidden ) _hidden.Add( steamId );
		else _hidden.Remove( steamId );
		PublishLooks();
	}

	// A rank's own permissions can change without an event
	public override void OnTick()
	{
		if ( RealTime.Now < _checkAt ) return;
		PublishLooks();
	}

	// Sends every online player's look that differs from the server's. It goes to everyone, and at once to whoever joins
	// next, so a vanished player's look is left out. Superuser answers who is hidden only for a player who may not know
	void PublishLooks()
	{
		_checkAt = RealTime.Now + CheckSeconds;
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		var entries = new List<string>();
		var players = Superuser.Players();
		Connection unaware = null;
		foreach ( var player in players )
		{
			if ( Superuser.Has( player, PermSeeHidden ) ) continue;
			unaware = player;
			break;
		}

		foreach ( var player in players )
		{
			var steamId = Superuser.SteamIdOf( player );
			if ( unaware is not null )
			{
				if ( Superuser.IsHidden( steamId, unaware ) ) _hidden.Add( steamId );
				else _hidden.Remove( steamId );
			}

			if ( _hidden.Contains( steamId ) ) continue;
			var entry = "";
			if ( !Superuser.Has( player, PermUse ) ) entry = VoiceVisualizerNet.LookOff;
			else
			{
				var look = LookOf( player, steamId );
				if ( look is not null ) entry = look.Style + ":" + look.Tint;
			}

			if ( entry != "" ) entries.Add( steamId + "=" + entry );
		}

		net.SetLooks( string.Join( ";", entries ) );
	}

	// Their own look first, then that of their highest rank that has one
	VoiceVisualizerLook LookOf( Connection player, string steamId )
	{
		if ( _looks.Count == 0 ) return null;
		var own = Find( steamId );
		if ( own is not null ) return own;
		var top = Find( VoiceVisualizerLook.RankPrefix + Superuser.RankOf( steamId ) );
		if ( top is not null ) return top;
		foreach ( var rank in Superuser.RanksOf( player ) )
		{
			var look = Find( VoiceVisualizerLook.RankPrefix + rank );
			if ( look is not null ) return look;
		}

		return null;
	}

	VoiceVisualizerLook Find( string who ) => _looks.ContainsKey( who ) ? _looks[who] : null;

	// Null when done, else why not
	string SetLook( string who, string name, string style, string tint )
	{
		var look = Find( who );
		if ( style == "" && tint == "" )
		{
			if ( look is null ) return "They have no look of their own.";
			_looks.Remove( who );
		}
		else
		{
			if ( look is null )
			{
				if ( _looks.Count >= MostLooks ) return "There are already " + MostLooks + " looks. Remove one first.";
				look = new VoiceVisualizerLook();
				look.Who = who;
				_looks[who] = look;
			}

			look.Name = name;
			look.Style = style;
			look.Tint = tint;
		}

		var problem = Store();
		PublishLooks();
		return problem;
	}

	void Load()
	{
		_looks.Clear();
		var root = Read( ReadFile( File ) );
		if ( root is null || !(root["looks"] is JsonArray) ) return;
		foreach ( var node in root["looks"] as JsonArray )
		{
			var item = node as JsonObject;
			if ( item is null ) continue;
			var look = new VoiceVisualizerLook();
			look.Who = Text( item, "who" );
			look.Name = Text( item, "name" );
			look.Style = VoiceVisualizerStyles.IsKnown( Text( item, "style" ) ) ? Text( item, "style" ) : "";
			look.Tint = Tint( Text( item, "color" ) );
			if ( look.Who != "" && look.IsSet ) _looks[look.Who] = look;
		}
	}

	string Store()
	{
		var items = new JsonArray();
		foreach ( var look in _looks.Values ) items.Add( look.ToJson() );
		var root = new JsonObject();
		root["looks"] = items;
		return WriteFile( File, root.ToJsonString() );
	}

	// "" for the style's own colours
	static string Tint( string value )
	{
		var tint = VoiceVisualizerConfig.NormalizeTint( value );
		return tint == VoiceVisualizerConfig.TintNatural ? "" : tint;
	}

	static JsonObject Read( string json )
	{
		if ( string.IsNullOrWhiteSpace( json ) ) return null;
		try { return JsonNode.Parse( json ) as JsonObject; }
		catch ( Exception ) { return null; }
	}

	static string Text( JsonObject item, string name ) => item.ContainsKey( name ) && item[name] is not null ? item[name].ToString() : "";

	// ---- The panel's requests. Superuser has checked the permission

	public override string OnAsk( string route, Connection caller, string body )
	{
		if ( route == "set" )
		{
			var parts = (body ?? "").Split( '|' );
			if ( parts.Length != 3 ) return "That didn't arrive whole.";
			var who = parts[0];
			var name = NameOf( who, caller );
			if ( name == "" ) return "No such player or rank.";
			if ( parts[1] != "" && !VoiceVisualizerStyles.IsKnown( parts[1] ) ) return "No such style.";
			return SetLook( who, name, parts[1], Tint( parts[2] ) ) ?? "";
		}

		return Looks( caller );
	}

	// "" when the caller can't know them
	string NameOf( string who, Connection caller )
	{
		// Also a rank that has been deleted since, to remove its look
		var known = Find( who );
		if ( known is not null ) return known.Name;
		if ( who.StartsWith( VoiceVisualizerLook.RankPrefix ) )
		{
			var rank = who.Substring( VoiceVisualizerLook.RankPrefix.Length );
			return Superuser.Ranks().Contains( rank ) ? rank : "";
		}

		var player = Superuser.FindPlayer( who );
		if ( player is null ) return Superuser.SeenName( who ) ?? "";
		return Superuser.IsHidden( who, caller ) ? "" : player.DisplayName;
	}

	// A line each: every rank, highest first, then the players with a look, then the others online
	string Looks( Connection caller )
	{
		var lines = new List<string>();
		var ranks = Superuser.Ranks();
		foreach ( var rank in ranks )
		{
			var look = Find( VoiceVisualizerLook.RankPrefix + rank );
			lines.Add( VoiceVisualizerLook.Line( VoiceVisualizerLook.RankPrefix + rank, look?.Style ?? "", look?.Tint ?? "", rank ) );
		}

		// A deleted rank's too, so it can be removed
		foreach ( var look in _looks.Values )
		{
			if ( !look.IsRank || !ranks.Contains( look.Name ) ) lines.Add( VoiceVisualizerLook.Line( look.Who, look.Style, look.Tint, look.Name ) );
		}

		foreach ( var player in Superuser.Players() )
		{
			var steamId = Superuser.SteamIdOf( player );
			if ( !_looks.ContainsKey( steamId ) && !Superuser.IsHidden( steamId, caller ) ) lines.Add( VoiceVisualizerLook.Line( steamId, "", "", player.DisplayName ) );
		}

		return string.Join( "\n", lines );
	}

	// ---- Commands

	public override void OnCommand( string command, Connection caller )
	{
		var net = VoiceVisualizerNet.EnsureHost( Game.ActiveScene );
		if ( net is null )
		{
			Superuser.Refuse( "failed", "The voice visualizer isn't running in this scene." );
			return;
		}

		var config = net.CurrentConfig();
		if ( command == "voicevis" )
		{
			Superuser.Reply( $"The voice visualizer is {(config.Enabled ? "on" : "off")}: {config.Style}, {config.Format} cards. {_looks.Count} players and ranks have their own look." );
		}
		else if ( command == "voicevis_style" )
		{
			var style = Superuser.ArgText( "style" );
			if ( Changes( style != config.Style, "style", style ) ) net.SetStyle( style );
		}
		else if ( command == "voicevis_format" )
		{
			var format = Superuser.ArgText( "format" );
			if ( Changes( format != config.Format, "format", format ) ) net.SetFormat( format );
		}
		else if ( command == "voicevis_toggle" )
		{
			var on = Superuser.ArgBoolean( "on" );
			if ( Changes( on != config.Enabled, "switch", on ? "on" : "off" ) ) net.SetEnabled( on );
		}
		else if ( command == "voicevis_demo" )
		{
			var seconds = Superuser.HasArg( "seconds" ) ? (int)Superuser.ArgInteger( "seconds" ) : 8;
			net.StartPreview( seconds, caller is not null ? caller.DisplayName : "", caller is not null ? Superuser.SteamIdOf( caller ) : "" );
			Superuser.Reply( seconds > 0 ? $"Playing a sample voice for {seconds} seconds." : "Stopped the sample voice." );
		}
		else if ( command == "voicevis_player" ) RunPlayer();
	}

	static bool Changes( bool different, string what, string value )
	{
		if ( different ) Superuser.Reply( $"The voice visualizer's {what} is now {value}." );
		else Superuser.Refuse( "nochange", $"The voice visualizer's {what} is already {value}." );
		return different;
	}

	void RunPlayer()
	{
		var steamId = Superuser.ArgPlayer( "player" );
		var style = Superuser.ArgText( "style" );
		if ( style == "default" ) style = "";
		var tint = Superuser.HasArg( "color" ) ? Superuser.ArgText( "color" ).Trim() : "";
		if ( tint != "" && VoiceVisualizerConfig.NormalizeTint( tint ) == VoiceVisualizerConfig.TintNatural && tint != VoiceVisualizerConfig.TintNatural )
		{
			Superuser.Refuse( "invalid", $"{tint} is no colour. Use #ff8800 or one of: {VoiceVisualizerConfig.TintChoices}." );
			return;
		}

		tint = Tint( tint );
		var player = Superuser.FindPlayer( steamId );
		var name = player is not null ? player.DisplayName : Superuser.SeenName( steamId );
		if ( string.IsNullOrEmpty( name ) ) name = steamId;
		var problem = SetLook( steamId, name, style, tint );
		if ( problem is not null )
		{
			Superuser.Refuse( "failed", problem );
			return;
		}

		Superuser.Target( steamId );
		Superuser.Reply( style == "" && tint == "" ? $"{name} uses the server's voice visualizer again." : $"{name} now has {(style == "" ? "the server's style" : style)}{(tint == "" ? "" : " in " + tint)}." );
	}
}
