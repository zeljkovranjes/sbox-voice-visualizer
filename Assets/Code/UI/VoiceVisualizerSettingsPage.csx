/// <summary>
/// The visualizer's settings without Superuser: a page in Sandbox's spawn menu (Utilities, Server) where the host or
/// a Sandbox admin picks the style and card format for everyone, turns the visualizer on or off, and plays a preview.
/// Hidden from other players, and while Superuser manages the visualizer. Changes go through
/// <see cref="VoiceVisualizerNet.RequestSettings"/>, which the host checks again.
/// </summary>
[Icon( "graphic_eq" )]
[Title( "Voice Visualizer" )]
[Group( "#spawnmenu.utility.group.server" )]
[Order( 5 )]
public sealed class VoiceVisualizerSettingsPage : UtilityPage
{
	public const int KindFormat = 1;
	public const int KindEnabled = 2;
	public const int KindPreview = 3;

	List<VoiceVisualizerSettingChip> _chips = new List<VoiceVisualizerSettingChip>();
	Sandbox.UI.Label _summary;
	Sandbox.UI.DropDown _styleDrop;
	string _shownJson = "";
	string _dropShown = "";

	public VoiceVisualizerSettingsPage()
	{
		AddClass( "page" );
		Style.FlexDirection = FlexDirection.Column;
		Style.PaddingLeft = Length.Pixels( 16f );
		Style.PaddingRight = Length.Pixels( 16f );
		Style.PaddingTop = Length.Pixels( 12f );
		Style.PaddingBottom = Length.Pixels( 16f );

		var intro = AddChild( new Sandbox.UI.Label( "Each speaker's card draws their voice as they talk. These settings apply to everyone on the server." ) );
		intro.Style.FontColor = VoiceVisualizerPalette.TextSecondary();
		intro.Style.FontSize = Length.Pixels( 13f );
		intro.Style.MarginBottom = Length.Pixels( 6f );

		_summary = AddChild( new Sandbox.UI.Label( "" ) );
		_summary.Style.FontColor = VoiceVisualizerPalette.TextPrimary();
		_summary.Style.FontSize = Length.Pixels( 13f );
		_summary.Style.MarginBottom = Length.Pixels( 4f );

		var styles = Section( "Style" );
		_styleDrop = styles.AddChild( new Sandbox.UI.DropDown() );
		_styleDrop.Style.MinWidth = Length.Pixels( 320f );
		for ( var i = 0; i < VoiceVisualizerStyles.Count; i++ )
		{
			var style = VoiceVisualizerStyles.At( i );
			_styleDrop.Options.Add( new Sandbox.UI.Option( style + "  ·  " + VoiceVisualizerStyles.Describe( style ), style ) );
		}

		var formats = Section( "Card format" );
		AddChip( formats, KindFormat, VoiceVisualizerConfig.FormatInline, "inline", "avatar and name, visualizer on the right", 0 );
		AddChip( formats, KindFormat, VoiceVisualizerConfig.FormatFull, "full", "visualizer across the whole card", 0 );

		var state = Section( "Visualizer" );
		AddChip( state, KindEnabled, "on", "on", "cards for everyone talking", 0 );
		AddChip( state, KindEnabled, "off", "off", "no cards or overhead bars", 0 );

		var preview = Section( "Preview" );
		AddChip( preview, KindPreview, "8", "play 8 s", "a sample voice on everyone's screen", 8 );
		AddChip( preview, KindPreview, "0", "stop", "", 0 );
	}

	public override bool IsPageVisible()
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is not null && net.ManagedBySuperuser ) return false;
		return VoiceVisualizerNet.CanManage( Connection.Local );
	}

	/// <summary>A chip was clicked: send the change to the host.</summary>
	public void Choose( VoiceVisualizerSettingChip chip )
	{
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null || chip is null ) return;

		if ( chip.Kind == KindPreview )
		{
			net.RequestDemo( chip.Seconds );
			return;
		}

		var config = net.CurrentConfig();
		var format = chip.Kind == KindFormat ? chip.Value : config.Format;
		var enabled = chip.Kind == KindEnabled ? chip.Value == "on" : config.Enabled;
		net.RequestSettings( config.Style, format, enabled );
	}

	public override void Tick()
	{
		base.Tick();
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null ) return;

		// A style picked in the dropdown goes to the host; the dropdown follows the host's style otherwise
		var picked = _styleDrop.Value is null ? "" : _styleDrop.Value.ToString();
		if ( picked != "" && picked != _dropShown )
		{
			_dropShown = picked;
			var current = net.CurrentConfig();
			if ( picked != current.Style ) net.RequestSettings( picked, current.Format, current.Enabled );
		}

		var json = net.ConfigJson ?? "";
		if ( json == _shownJson ) return;
		_shownJson = json;

		var config = net.CurrentConfig();
		_summary.Text = $"Now: {config.Style} ({VoiceVisualizerStyles.Describe( config.Style )}), {config.Format} cards, {(config.Enabled ? "on" : "off")}.";
		if ( _dropShown != config.Style )
		{
			_dropShown = config.Style;
			_styleDrop.Select( config.Style, false );
		}
		for ( var i = 0; i < _chips.Count; i++ )
		{
			var chip = _chips[i];
			var selected = false;
			if ( chip.Kind == KindFormat ) selected = chip.Value == config.Format;
			else if ( chip.Kind == KindEnabled ) selected = (chip.Value == "on") == config.Enabled;
			chip.SetSelected( selected );
		}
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

	void AddChip( Sandbox.UI.Panel row, int kind, string value, string label, string hint, int seconds )
	{
		var chip = new VoiceVisualizerSettingChip( this, kind, value, label, hint, seconds );
		row.AddChild( chip );
		_chips.Add( chip );
	}
}

/// <summary>One clickable choice on the <see cref="VoiceVisualizerSettingsPage"/>.</summary>
public sealed class VoiceVisualizerSettingChip : Sandbox.UI.Panel
{
	VoiceVisualizerSettingsPage _page;

	public int Kind { get; private set; }
	public string Value { get; private set; } = "";
	public int Seconds { get; private set; }

	public VoiceVisualizerSettingChip( VoiceVisualizerSettingsPage page, int kind, string value, string label, string hint, int seconds )
	{
		_page = page;
		Kind = kind;
		Value = value;
		Seconds = seconds;

		Style.FlexDirection = FlexDirection.Row;
		Style.AlignItems = Align.Center;
		Style.PaddingLeft = Length.Pixels( 8f );
		Style.PaddingRight = Length.Pixels( 10f );
		Style.PaddingTop = Length.Pixels( 6f );
		Style.PaddingBottom = Length.Pixels( 6f );
		Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWell();
		Style.BorderWidth = Length.Pixels( 1f );
		Style.BorderColor = VoiceVisualizerPalette.LineOutline();
		Style.PointerEvents = PointerEvents.All;
		Style.Set( "cursor", "pointer" );

		var name = AddChild( new Sandbox.UI.Label( label ) );
		name.Style.FontColor = VoiceVisualizerPalette.TextPrimary();
		name.Style.FontSize = Length.Pixels( 13f );

		if ( hint != "" )
		{
			var detail = AddChild( new Sandbox.UI.Label( hint ) );
			detail.Style.FontColor = VoiceVisualizerPalette.TextSecondary();
			detail.Style.FontSize = Length.Pixels( 11f );
			detail.Style.MarginLeft = Length.Pixels( 6f );
		}
	}

	public void SetSelected( bool selected )
	{
		Style.BorderColor = selected ? VoiceVisualizerPalette.AccentLocalMic( 1f ) : VoiceVisualizerPalette.LineOutline();
		Style.BackgroundColor = selected ? VoiceVisualizerPalette.SurfaceAvatarWell() : VoiceVisualizerPalette.SurfaceWell();
	}

	protected override void OnClick( MousePanelEvent e )
	{
		base.OnClick( e );
		_page.Choose( this );
	}
}
