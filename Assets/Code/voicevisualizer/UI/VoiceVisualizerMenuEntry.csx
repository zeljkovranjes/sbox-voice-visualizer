/// <summary>
/// The voice visualizer in Sandbox's C menu: a plain grey tile in the row of launcher tiles addons share
/// (<c>addon-shortcuts</c>, Picasso's is in it too), and under it the list of all styles. Only the server's owner can
/// pick one; others see which is on. Works with or without the other addons, whichever comes first, and touches only
/// its own tile. Costs one check a frame while the C menu is closed.
/// </summary>
public sealed class VoiceVisualizerMenuEntry
{
	const string RowClass = "addon-shortcuts";
	const string TileClass = "vv-shortcut";
	const float FindSeconds = 2f;
	const float CheckSeconds = 0.5f;
	const float PreviewSeconds = 4f;

	// The row as Picasso lays it out, for when this addon makes it
	const string RowStyle = @"
.vv-shortcut-row { position: absolute; top: 56px; left: 2vw; right: calc( 583px + 4vw ); flex-direction: row; flex-wrap: wrap; gap: 8px; pointer-events: none; z-index: 150; }
.vv-shortcut-row.vv-beside-column { left: calc( 2vw + 88px ); }";

	const string TileStyle = @"
.vv-shortcut { width: 88px; flex-shrink: 0; flex-direction: column; align-items: center; pointer-events: all; cursor: pointer; }
.vv-shortcut .vv-tile { position: relative; width: 64px; height: 64px; align-items: center; justify-content: center; border-radius: 9px; border: 2px solid rgba( 255, 255, 255, 0.28 ); background-color: #2c2e33; transition: filter 90ms ease-out; pointer-events: none; }
.vv-shortcut:hover .vv-tile { filter: brightness( 1.25 ); }
.vv-shortcut:active .vv-tile { filter: brightness( 0.9 ); }
.vv-shortcut .vv-glyph { font-family: Material Icons; font-size: 38px; line-height: 38px; color: #ececee; pointer-events: none; }
.vv-shortcut .vv-caption { margin-top: 4px; font-family: Poppins; font-size: 12px; font-weight: 600; color: white; text-align: center; text-shadow: 0px 1px 3px black; pointer-events: none; }";

	const string ListStyle = @"
.vv-cover { position: absolute; left: 0px; top: 0px; width: 100%; height: 100%; pointer-events: all; z-index: 159; }
.vv-styles { position: absolute; width: 340px; flex-direction: column; padding: 4px; background-color: rgba( 18, 19, 22, 0.98 ); border: 1px solid rgba( 255, 255, 255, 0.14 ); border-radius: 4px; pointer-events: all; z-index: 160; overflow-y: scroll; }
.vv-styles .vv-note { padding: 6px 12px 8px 12px; font-family: Poppins; font-size: 12px; color: #8d9098; flex-shrink: 0; pointer-events: none; }
.vv-styles .vv-row { height: 28px; flex-shrink: 0; flex-direction: row; align-items: center; padding: 0px 12px; border-radius: 3px; }
.vv-styles .vv-row .vv-name { width: 84px; flex-shrink: 0; font-family: Poppins; font-size: 13px; color: #c9cbd1; pointer-events: none; }
.vv-styles .vv-row .vv-about { flex-grow: 1; font-family: Poppins; font-size: 12px; color: #74777f; white-space: nowrap; pointer-events: none; }
.vv-styles .vv-row .vv-check { width: 16px; font-family: Material Icons; font-size: 16px; line-height: 16px; color: #ececee; opacity: 0; pointer-events: none; }
.vv-styles .vv-row.on { background-color: rgba( 255, 255, 255, 0.08 ); }
.vv-styles .vv-row.on .vv-name { color: white; font-weight: 600; }
.vv-styles .vv-row.on .vv-check { opacity: 1; }
.vv-styles.free .vv-row { cursor: pointer; }
.vv-styles.free .vv-row:hover { background-color: rgba( 255, 255, 255, 0.13 ); }
.vv-styles.free .vv-row:hover .vv-name { color: white; }";

	Sandbox.UI.Panel _host;
	Sandbox.UI.Panel _context;
	Sandbox.UI.Panel _tile;
	Sandbox.UI.Panel _cover;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Label _note;
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	VoiceVisualizerNet _net;
	string _shownStyle = "";
	bool _shownFree;
	bool _wasOpen;
	float _lookedAt = -100f;
	float _checkedAt = -100f;

	/// <summary>Called every frame.</summary>
	public void Follow( Scene scene, VoiceVisualizerNet net )
	{
		_net = net;
		if ( !_host.IsValid() )
		{
			if ( RealTime.Now - _lookedAt < FindSeconds ) return;
			_lookedAt = RealTime.Now;
			foreach ( var component in scene.GetAllComponents<PanelComponent>() )
			{
				var panel = component.Panel;
				if ( !panel.IsValid() || panel.ElementName != "spawnmenuhost" ) continue;
				_host = panel;
				break;
			}

			if ( !_host.IsValid() ) return;
		}

		var open = _host.HasClass( "open" );
		if ( !open )
		{
			if ( _wasOpen ) CloseList();
			_wasOpen = false;
			return;
		}

		if ( !_wasOpen || RealTime.Now - _checkedAt >= CheckSeconds )
		{
			_checkedAt = RealTime.Now;
			_wasOpen = true;
			Attach();
		}

		if ( _list is not null ) ShowState();
	}

	/// <summary>Takes the tile and the list away.</summary>
	public void Remove()
	{
		CloseList();
		if ( !_tile.IsValid() ) return;
		var row = _tile.Parent;
		_tile.Delete( true );
		_tile = null;
		if ( row.IsValid() && row.HasClass( "vv-shortcut-row" ) && row.Children.All( x => x.IsDeleting ) ) row.Delete( true );
	}

	void Attach()
	{
		if ( !_context.IsValid() ) _context = FindContext( _host, 4 );
		if ( _context is null ) return;

		Sandbox.UI.Panel row = null;
		var column = false;
		foreach ( var child in _context.Children )
		{
			if ( child.IsDeleting ) continue;
			if ( child.HasClass( RowClass ) ) row = child;
			if ( child.HasClass( "pmc-desktop-icons" ) || child.HasClass( "tp-desktop-icons" ) ) column = true;
		}

		if ( row is null )
		{
			row = _context.AddChild<Sandbox.UI.Panel>( RowClass );
			row.AddClass( "vv-shortcut-row" );
			row.StyleSheet.Parse( RowStyle, true );
		}

		row.SetClass( "vv-beside-column", column );
		if ( _tile.IsValid() && !_tile.IsDeleting && _tile.Parent == row ) return;

		// One left by an earlier version of this script
		foreach ( var child in row.Children.ToList() )
		{
			if ( child.HasClass( TileClass ) ) child.Delete( true );
		}

		_tile = row.AddChild<Sandbox.UI.Panel>( TileClass );
		_tile.StyleSheet.Parse( TileStyle, true );
		var face = _tile.AddChild<Sandbox.UI.Panel>( "vv-tile" );
		face.AddChild( new Sandbox.UI.Label( "graphic_eq", "vv-glyph" ) );
		_tile.AddChild( new Sandbox.UI.Label( "VOICE", "vv-caption" ) );
		_tile.Tooltip = "Voice visualizer style";
		Listen( _tile, "onclick", Toggle );
		KeepClicks( _tile );
	}

	// Sandbox's inspect menu, one of the modes of its spawn menu
	static Sandbox.UI.Panel FindContext( Sandbox.UI.Panel from, int depth )
	{
		if ( from.ElementName == "contextmenuhost" ) return from;
		if ( depth == 0 ) return null;
		foreach ( var child in from.Children )
		{
			if ( child.IsDeleting ) continue;
			var found = FindContext( child, depth - 1 );
			if ( found is not null ) return found;
		}

		return null;
	}

	void Toggle( Sandbox.UI.PanelEvent e )
	{
		e.StopPropagation();
		if ( _list is not null ) CloseList();
		else OpenList();
	}

	void OpenList()
	{
		var context = _context;
		if ( !context.IsValid() || !_net.IsValid() ) return;
		_net.AskMayChange();

		// A click anywhere else closes the list and does nothing more
		_cover = context.AddChild<Sandbox.UI.Panel>( "vv-cover" );
		_cover.StyleSheet.Parse( ListStyle, true );
		Listen( _cover, "onmousedown", Close );
		_list = context.AddChild<Sandbox.UI.Panel>( "vv-styles" );
		_list.StyleSheet.Parse( ListStyle, true );
		KeepClicks( _list );

		var scale = context.ScaleFromScreen;
		var top = (_tile.Box.Rect.Bottom - context.Box.Rect.Top) * scale + 6f;
		_list.Style.Left = Length.Pixels( (_tile.Box.Rect.Left - context.Box.Rect.Left) * scale + 12f );
		_list.Style.Top = Length.Pixels( top );
		_list.Style.MaxHeight = Length.Pixels( MathF.Max( 200f, context.Box.Rect.Height * scale - top - 24f ) );

		_note = _list.AddChild( new Sandbox.UI.Label( "", "vv-note" ) );
		_rows.Clear();
		for ( var i = 0; i < VoiceVisualizerStyles.Count; i++ )
		{
			var style = VoiceVisualizerStyles.At( i );
			var row = _list.AddChild<Sandbox.UI.Panel>( "vv-row" );
			row.AddChild( new Sandbox.UI.Label( VoiceVisualizerStyles.Title( style ), "vv-name" ) );
			row.AddChild( new Sandbox.UI.Label( VoiceVisualizerStyles.Describe( style ), "vv-about" ) );
			row.AddChild( new Sandbox.UI.Label( "check", "vv-check" ) );
			Listen( row, "onclick", e => Pick( style ) );
			_rows.Add( row );
		}

		_shownStyle = "";
		ShowState();
	}

	void ShowState()
	{
		if ( !_net.IsValid() ) return;
		var style = _net.CurrentConfig().Style;
		var free = _net.MayChange;
		if ( style == _shownStyle && free == _shownFree ) return;
		_shownStyle = style;
		_shownFree = free;
		_note.Text = free ? "Voice visualizer style for everyone" : "Only the server owner can change the style.";
		_list.SetClass( "free", free );
		for ( var i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "on", VoiceVisualizerStyles.At( i ) == style );
	}

	void Pick( string style )
	{
		if ( !_net.IsValid() || !_net.MayChange ) return;
		_net.RequestStyle( style );
		var local = Connection.Local;
		if ( local is not null ) _net.PreviewHere( PreviewSeconds, local.DisplayName, local.SteamId.ToString() );
		CloseList();
	}

	void Close( Sandbox.UI.PanelEvent e )
	{
		e.StopPropagation();
		CloseList();
	}

	void CloseList()
	{
		if ( _list is null ) return;
		if ( _list.IsValid() ) _list.Delete( true );
		if ( _cover.IsValid() ) _cover.Delete( true );
		_list = null;
		_cover = null;
		_rows.Clear();
	}

	// A press on our panels must not select or drag the prop behind the menu
	static void KeepClicks( Sandbox.UI.Panel panel )
	{
		Listen( panel, "onmousedown", e => e.StopPropagation() );
		Listen( panel, "onmouseup", e => e.StopPropagation() );
	}

	static void Listen( Sandbox.UI.Panel panel, string name, System.Action<Sandbox.UI.PanelEvent> heard )
	{
		panel.AddEventListener( name, heard );
	}
}
