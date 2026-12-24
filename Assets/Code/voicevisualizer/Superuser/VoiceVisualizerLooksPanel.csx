/// <summary>
/// Above the visualizer's settings in Superuser: who has a style and colour of their own. One list, never taller than a
/// few lines, holds the ranks, then the players who have a look, then the rest of those online; the search goes through
/// all. The controls and a card playing a sample voice are for the one picked. The server checks and keeps everything.
/// </summary>
public sealed class VoiceVisualizerLooksPanel : SuperuserPanel
{
	const string Server = "default";
	const string Custom = "custom";
	const float LineHeight = 28f;
	// Half a line shows that the list goes on
	const float LinesInView = 6.5f;

	const string Sheet = @"
.vv-looks { flex-direction: column; flex-shrink: 0; overflow-y: scroll; scrollbar-width: 0px; padding: 0px 4px; border-radius: 8px; background-color: rgba( 0, 0, 0, 0.22 ); }
.vv-looks .vv-space { flex-shrink: 0; width: 100%; }
.vv-look { height: 28px; flex-shrink: 0; flex-direction: row; align-items: center; padding: 0px 8px; border-radius: 5px; font-family: Gothic A1; font-size: 14px; color: #f0f1f3; cursor: pointer; }
.vv-look:hover { background-color: #383e47; }
.vv-look.picked { background-color: #303239; }
.vv-look .vv-who { flex-grow: 1; flex-shrink: 1; min-width: 0px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; pointer-events: none; }
.vv-look .vv-kind { flex-shrink: 0; margin-left: 8px; font-size: 13px; color: #a9adb6; pointer-events: none; }
.vv-look .vv-style { width: 110px; flex-shrink: 0; margin-left: 16px; font-size: 13px; color: #a9adb6; pointer-events: none; }
.vv-look .vv-dot { width: 12px; height: 12px; flex-shrink: 0; border-radius: 6px; pointer-events: none; }
.vv-look.heading { cursor: default; background-color: transparent; }
.vv-look.heading .vv-who { font-size: 13px; color: #a9adb6; }
.vv-look.off { display: none; }";

	SuperuserTextField _search;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _before;
	Sandbox.UI.Panel _after;
	List<VoiceVisualizerLookLine> _lines = new List<VoiceVisualizerLookLine>();
	int _first = -1;

	List<VoiceVisualizerLook> _all = new List<VoiceVisualizerLook>();
	// What the search leaves, with a heading (nobody's look) before each group
	List<VoiceVisualizerLook> _found = new List<VoiceVisualizerLook>();
	VoiceVisualizerLook _picked;

	Sandbox.UI.Label _hint;
	Sandbox.UI.Panel _controls;
	SuperuserDropdown _styles;
	SuperuserDropdown _colors;
	SuperuserTextField _hex;
	SuperuserButton _remove;

	VoiceVisualizerCard _card;
	VoiceVisualizerSpeaker _speaker = new VoiceVisualizerSpeaker();
	VoiceVisualizerDemoSignal _voice = new VoiceVisualizerDemoSignal();
	VoiceVisualizerConfig _look = new VoiceVisualizerConfig();
	string _serverJson = "-";

	public override void Build()
	{
		StyleSheet.Parse( Sheet, true );
		var card = Card( this, "Own looks" );
		Text( card, "Pick a rank or player to give them their own style and colour. A player's own look wins over their rank's. Everyone else uses the server's style, which an owner picks in the C menu." );
		_search = Field( card, "Search ranks and players by name or Steam ID", 48 );
		_search.OnTextEdited = value =>
		{
			// The controls are only ever for someone in the list
			Pick( null );
			Find( true );
		};

		_list = card.AddChild<Sandbox.UI.Panel>( "vv-looks" );
		_list.CanDragScroll = false;
		_before = _list.AddChild<Sandbox.UI.Panel>( "vv-space" );
		for ( var i = 0; i < (int)LinesInView + 2; i++ ) _lines.Add( _list.AddChild( new VoiceVisualizerLookLine( Pick ) ) );
		_after = _list.AddChild<Sandbox.UI.Panel>( "vv-space" );

		var row = Row( card );
		row.Style.AlignItems = Align.Center;
		var stage = row.AddChild<Sandbox.UI.Panel>();
		stage.Style.Width = Length.Pixels( 284f );
		stage.Style.Height = Length.Pixels( 50f );
		stage.Style.FlexShrink = 0f;
		stage.Style.AlignItems = Align.Center;
		_card = new VoiceVisualizerCard( stage );
		_hint = Text( row, "This is the server's style." );
		_controls = Row( row );

		_styles = Choice( _controls, "", value => Save() );
		_styles.Add( Server, "Server's style" );
		foreach ( var key in VoiceVisualizerStyles.ChoiceList.Split( ',' ) ) _styles.Add( key, VoiceVisualizerStyles.Title( key ) );
		_styles.Style.Width = Length.Pixels( 150f );
		_colors = Choice( _controls, "", value => Save() );
		foreach ( var key in VoiceVisualizerConfig.TintChoices.Split( ',' ) )
			_colors.Add( key, key == VoiceVisualizerConfig.TintNatural ? "Its own colours" : key.Substring( 0, 1 ).ToUpperInvariant() + key.Substring( 1 ) );
		_colors.Add( Custom, "Custom" );
		_colors.Style.Width = Length.Pixels( 160f );
		_hex = Field( _controls, "#ff8800", 7 );
		_hex.Style.Width = Length.Pixels( 90f );
		_hex.OnTextEdited = value => Save();
		_remove = Button( _controls, "Remove", "ghost", Remove );

		Pick( null );
		Load();
	}

	// ---- The list

	void Load() => Ask( "looks", "", Show );

	void Show( bool ok, string answer )
	{
		if ( !ok )
		{
			Toast( answer, "error" );
			return;
		}

		var who = _picked is not null ? _picked.Who : "";
		_all.Clear();
		VoiceVisualizerLook picked = null;
		foreach ( var line in answer.Split( '\n' ) )
		{
			var look = VoiceVisualizerLook.FromLine( line );
			if ( look is null ) continue;
			_all.Add( look );
			if ( look.Who == who ) picked = look;
		}

		// Players by name; the ranks stay highest first
		_all = _all.OrderBy( x => x.IsRank ? "" : x.Key ).ToList();
		Find( false );
		Pick( picked );
	}

	void Find( bool toTop )
	{
		var query = (_search.Text ?? "").Trim().ToLowerInvariant();
		_found.Clear();
		var ranks = new List<VoiceVisualizerLook>();
		var own = new List<VoiceVisualizerLook>();
		var others = new List<VoiceVisualizerLook>();
		foreach ( var look in _all )
		{
			if ( query != "" && !look.Key.Contains( query ) ) continue;
			if ( look.IsRank ) ranks.Add( look );
			else if ( look.IsSet ) own.Add( look );
			else others.Add( look );
		}

		Group( "Ranks", ranks );
		Group( "Players with their own look", own );
		Group( "Other players online", others );
		if ( toTop ) _list.ScrollOffset = Vector2.Zero;
		_list.Style.Height = Length.Pixels( MathF.Min( MathF.Max( _found.Count, 1 ), LinesInView ) * LineHeight );
		if ( _found.Count == 0 ) _found.Add( Heading( "No rank or player by that name. A player needs to be online or have a look already." ) );
		_first = -1;
	}

	void Group( string title, List<VoiceVisualizerLook> looks )
	{
		if ( looks.Count == 0 ) return;
		_found.Add( Heading( title + " (" + looks.Count + ")" ) );
		_found.AddRange( looks );
	}

	static VoiceVisualizerLook Heading( string text )
	{
		var heading = new VoiceVisualizerLook();
		heading.Name = text;
		return heading;
	}

	// Only the lines in view exist; two spacers stand in for the rest
	void Place()
	{
		var shown = Math.Min( _lines.Count, _found.Count );
		var first = Math.Clamp( (int)(_list.ScrollOffset.y * ScaleFromScreen / LineHeight), 0, _found.Count - shown );
		if ( first == _first ) return;
		_first = first;
		_before.Style.Height = Length.Pixels( first * LineHeight );
		_after.Style.Height = Length.Pixels( (_found.Count - first - shown) * LineHeight );
		for ( var i = 0; i < _lines.Count; i++ )
		{
			var look = i < shown ? _found[first + i] : null;
			_lines[i].Show( look, look is not null && look == _picked );
		}
	}

	// ---- The one picked

	void Pick( VoiceVisualizerLook look )
	{
		_picked = look;
		_first = -1;
		_hint.Style.Display = look is null ? DisplayMode.Flex : DisplayMode.None;
		_controls.Style.Display = look is null ? DisplayMode.None : DisplayMode.Flex;
		if ( look is not null )
		{
			var hex = VoiceVisualizerPalette.IsHex( look.Tint );
			_styles.Set( look.Style == "" ? Server : look.Style, false );
			_colors.Set( hex ? Custom : look.Tint == "" ? VoiceVisualizerConfig.TintNatural : look.Tint, false );
			_hex.Text = hex ? look.Tint : "";
		}

		Refresh();
	}

	// The preview, and which controls make sense
	void Refresh()
	{
		var local = Connection.Local;
		_speaker.Name = _picked is not null ? _picked.Name : "Server";
		_speaker.SteamId = _picked is not null && !_picked.IsRank ? _picked.Who : local is not null ? local.SteamId.ToString() : "";
		_hex.Style.Display = _colors.Value == Custom ? DisplayMode.Flex : DisplayMode.None;
		_remove.Style.Display = _picked is not null && _picked.IsSet ? DisplayMode.Flex : DisplayMode.None;
		_serverJson = "-";
	}

	void Save()
	{
		if ( _picked is null ) return;
		var tint = _colors.Value == VoiceVisualizerConfig.TintNatural ? "" : _colors.Value;
		if ( tint == Custom )
		{
			// Still typing the colour
			if ( !VoiceVisualizerPalette.IsHex( _hex.Text ) )
			{
				Refresh();
				return;
			}

			tint = VoiceVisualizerConfig.NormalizeTint( _hex.Text );
		}

		Keep( _styles.Value == Server ? "" : _styles.Value, tint );
	}

	void Remove()
	{
		if ( _picked is null ) return;
		Keep( "", "" );
		Pick( _picked );
	}

	void Keep( string style, string tint )
	{
		var look = _picked;
		if ( look.Style == style && look.Tint == tint )
		{
			Refresh();
			return;
		}

		var moved = look.IsSet;
		look.Style = style;
		look.Tint = tint;
		if ( moved != look.IsSet ) Find( false );
		_first = -1;
		Refresh();
		Ask( "set", look.Who + "|" + style + "|" + tint, Saved );
	}

	void Saved( bool ok, string problem )
	{
		if ( ok && problem == "" ) return;
		Toast( problem, "error" );
		// Back to what the server has
		Load();
	}

	public override void OnTick()
	{
		if ( _card is null ) return;
		Place();
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		if ( net.ConfigJson != _serverJson )
		{
			_serverJson = net.ConfigJson;
			_look = net.CurrentConfig().Clone();
			_look.Scale = 1.2f;
			_look.ShowAvatars = true;
			if ( _picked is not null && _picked.Style != "" ) _look.Style = _picked.Style;
			if ( _picked is not null && _picked.Tint != "" ) _look.Tint = _picked.Tint;
		}

		_speaker.Amplitude = _voice.Sample( RealTime.Now );
		_speaker.Visemes = _voice.Visemes;
		_card.Show( _speaker, _look, RealTime.Delta, 1f / 60f, 0f, true, false );
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( _card is not null ) _card.Dispose();
	}
}

/// <summary>One line of the <see cref="VoiceVisualizerLooksPanel"/>'s list, reused for others as it scrolls.</summary>
public sealed class VoiceVisualizerLookLine : Sandbox.UI.Panel
{
	System.Action<VoiceVisualizerLook> _clicked;
	VoiceVisualizerLook _look;
	Sandbox.UI.Label _who;
	Sandbox.UI.Label _kind;
	Sandbox.UI.Panel _dot;
	Sandbox.UI.Label _style;

	public VoiceVisualizerLookLine( System.Action<VoiceVisualizerLook> clicked )
	{
		_clicked = clicked;
		AddClass( "vv-look" );
		_who = AddChild( new Sandbox.UI.Label( "", "vv-who" ) );
		_who.Tokenize = false;
		_kind = AddChild( new Sandbox.UI.Label( "", "vv-kind" ) );
		_style = AddChild( new Sandbox.UI.Label( "", "vv-style" ) );
		_dot = AddChild<Sandbox.UI.Panel>( "vv-dot" );
	}

	/// <summary>A look of nobody's is a heading; null hides the line.</summary>
	public void Show( VoiceVisualizerLook look, bool picked )
	{
		_look = look;
		SetClass( "off", look is null );
		if ( look is null ) return;
		var heading = look.Who == "";
		SetClass( "heading", heading );
		SetClass( "picked", picked );
		_who.Text = look.Name;
		_kind.Text = look.IsRank ? "Rank" : "";
		_style.Text = heading || !look.IsSet ? "" : look.Style == "" ? "Server's style" : VoiceVisualizerStyles.Title( look.Style );
		var hex = VoiceVisualizerPalette.IsHex( look.Tint ) ? look.Tint : VoiceVisualizerPalette.NamedTint( look.Tint );
		_dot.Style.BackgroundColor = hex == "" ? Color.Transparent : VoiceVisualizerPalette.FromHex( hex );
	}

	protected override void OnClick( MousePanelEvent e )
	{
		base.OnClick( e );
		if ( _look is not null && _look.Who != "" ) _clicked( _look );
	}
}
