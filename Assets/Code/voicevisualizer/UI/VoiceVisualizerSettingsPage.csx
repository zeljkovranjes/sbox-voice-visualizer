/// <summary>
/// The rest of the owner's settings, in Sandbox's spawn menu under Utilities, Server: the style again, the card format,
/// on or off, and a sample voice. The host checks every change.
/// </summary>
[Icon( "graphic_eq" )]
[Title( "Voice Visualizer" )]
[Group( "#spawnmenu.utility.group.server" )]
[Order( 5 )]
public sealed class VoiceVisualizerSettingsPage : UtilityPage
{
	List<VoiceVisualizerSettingChip> _styles = new List<VoiceVisualizerSettingChip>();
	List<VoiceVisualizerSettingChip> _formats = new List<VoiceVisualizerSettingChip>();
	List<VoiceVisualizerSettingChip> _states = new List<VoiceVisualizerSettingChip>();
	Sandbox.UI.Label _speakers;
	string _shownJson = "";

	public VoiceVisualizerSettingsPage()
	{
		AddClass( "page" );
		Style.FlexDirection = FlexDirection.Column;
		Style.PaddingLeft = Length.Pixels( 16f );
		Style.PaddingRight = Length.Pixels( 16f );
		Style.PaddingTop = Length.Pixels( 12f );
		Style.PaddingBottom = Length.Pixels( 16f );
		Note( "Each speaker's card draws their voice as they talk. These settings apply to everyone on the server." );

		var styles = Section( "Style" );
		for ( var i = 0; i < VoiceVisualizerStyles.Count; i++ )
		{
			var style = VoiceVisualizerStyles.At( i );
			var chip = Chip( styles, style, VoiceVisualizerStyles.Title( style ), "", PickStyle );
			chip.Tooltip = VoiceVisualizerStyles.Describe( style );
			_styles.Add( chip );
		}

		var formats = Section( "Card format" );
		_formats.Add( Chip( formats, VoiceVisualizerConfig.FormatInline, "Inline", "beside the name", PickFormat ) );
		_formats.Add( Chip( formats, VoiceVisualizerConfig.FormatFull, "Full", "across the whole card", PickFormat ) );
		var states = Section( "Visualizer" );
		_states.Add( Chip( states, "on", "On", "", PickState ) );
		_states.Add( Chip( states, "off", "Off", "", PickState ) );
		var preview = Section( "Preview" );
		Chip( preview, "8", "Play 8 seconds", "a sample voice on everyone's screen", PickPreview );
		Chip( preview, "0", "Stop", "", PickPreview );
		_speakers = Note( "" );
		_speakers.Style.MarginTop = Length.Pixels( 18f );
	}

	public override bool IsPageVisible()
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null ) return false;
		net.AskMayChange();
		return net.MayChange;
	}

	public override void Tick()
	{
		base.Tick();
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null ) return;

		if ( net.ConfigJson == _shownJson ) return;
		_shownJson = net.ConfigJson;
		var config = net.CurrentConfig();
		for ( var i = 0; i < _styles.Count; i++ ) _styles[i].Mark( _styles[i].Value == config.Style );
		for ( var i = 0; i < _formats.Count; i++ ) _formats[i].Mark( _formats[i].Value == config.Format );
		for ( var i = 0; i < _states.Count; i++ ) _states[i].Mark( (_states[i].Value == "on") == config.Enabled );
		// The list s&box itself draws can only be turned off by the game's settings or by each player
		_speakers.Text = Sandbox.Platform.VoiceChat.ShowSpeakers
			? "s&box also shows its own list of who is talking. An addon can't hide it: turn off VoiceChatShowSpeakers in the server's copy of Sandbox (ProjectSettings/Platform.config), or each player turns off the speaker list in their s&box settings."
			: "";
	}

	void PickStyle( string value )
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is not null ) net.RequestStyle( value );
	}

	void PickFormat( string value )
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is not null ) net.RequestFormat( value );
	}

	void PickState( string value )
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is not null ) net.RequestEnabled( value == "on" );
	}

	void PickPreview( string value )
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is not null ) net.RequestPreview( value == "0" ? 0 : 8 );
	}

	Sandbox.UI.Label Note( string text )
	{
		var note = AddChild( new Sandbox.UI.Label( text ) );
		note.Style.FontColor = VoiceVisualizerPalette.TextSecondary();
		note.Style.FontSize = Length.Pixels( 13f );
		return note;
	}

	Sandbox.UI.Panel Section( string title )
	{
		var heading = AddChild( new Sandbox.UI.Label( title ) );
		heading.Style.FontColor = VoiceVisualizerPalette.TextPrimary();
		heading.Style.FontSize = Length.Pixels( 14f );
		heading.Style.FontWeight = 700;
		heading.Style.MarginTop = Length.Pixels( 14f );
		heading.Style.MarginBottom = Length.Pixels( 6f );

		var row = AddChild<Sandbox.UI.Panel>();
		row.Style.FlexDirection = FlexDirection.Row;
		row.Style.FlexWrap = Wrap.Wrap;
		row.Style.RowGap = Length.Pixels( 6f );
		row.Style.ColumnGap = Length.Pixels( 6f );
		return row;
	}

	VoiceVisualizerSettingChip Chip( Sandbox.UI.Panel row, string value, string label, string hint, System.Action<string> picked )
		=> row.AddChild( new VoiceVisualizerSettingChip( value, label, hint, picked ) );
}

/// <summary>One choice on the <see cref="VoiceVisualizerSettingsPage"/>.</summary>
public sealed class VoiceVisualizerSettingChip : Sandbox.UI.Panel
{
	System.Action<string> _picked;

	public string Value { get; private set; }

	public VoiceVisualizerSettingChip( string value, string label, string hint, System.Action<string> picked )
	{
		Value = value;
		_picked = picked;
		Style.FlexDirection = FlexDirection.Row;
		Style.AlignItems = Align.Center;
		Style.PaddingLeft = Length.Pixels( 10f );
		Style.PaddingRight = Length.Pixels( 10f );
		Style.PaddingTop = Length.Pixels( 6f );
		Style.PaddingBottom = Length.Pixels( 6f );
		Style.BorderWidth = Length.Pixels( 1f );
		Style.PointerEvents = PointerEvents.All;
		Style.Set( "cursor", "pointer" );
		Mark( false );

		var name = AddChild( new Sandbox.UI.Label( label ) );
		name.Style.FontColor = VoiceVisualizerPalette.TextPrimary();
		name.Style.FontSize = Length.Pixels( 13f );
		if ( hint == "" ) return;
		var detail = AddChild( new Sandbox.UI.Label( hint ) );
		detail.Style.FontColor = VoiceVisualizerPalette.TextSecondary();
		detail.Style.FontSize = Length.Pixels( 11f );
		detail.Style.MarginLeft = Length.Pixels( 6f );
	}

	public void Mark( bool on )
	{
		Style.BorderColor = on ? VoiceVisualizerPalette.TextPrimary() : VoiceVisualizerPalette.LineOutline();
		Style.BackgroundColor = on ? VoiceVisualizerPalette.SurfaceAvatarWell() : VoiceVisualizerPalette.SurfaceWell();
	}

	protected override void OnClick( MousePanelEvent e )
	{
		base.OnClick( e );
		_picked( Value );
	}
}
