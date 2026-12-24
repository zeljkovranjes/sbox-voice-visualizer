/// <summary>
/// The player's own voice visualizer: a card for everyone talking, the bars over the heads of those in view, and the
/// style button in the C menu. Only on a player's machine, never on a dedicated server. Sits in the HUD's margin, above
/// the vitals in a bottom corner, and hides with the corner notices (the camera weapon and freecam hide them).
/// </summary>
public sealed class VoiceVisualizerHud : PanelComponent
{
	public const string ObjectName = "Voice Visualizer HUD";
	const float DrawSeconds = 1f / 60f;
	// From this many cards on, each is drawn 30 times a second
	const int Crowd = 5;

	Sandbox.UI.Panel _worldLayer;
	Sandbox.UI.Panel _stack;
	List<VoiceVisualizerCard> _cards = new List<VoiceVisualizerCard>();
	VoiceVisualizerVoiceFeed _feed = new VoiceVisualizerVoiceFeed();
	VoiceVisualizerGlowLod _glow = new VoiceVisualizerGlowLod();
	VoiceVisualizerNameplates _nameplates = new VoiceVisualizerNameplates();
	VoiceVisualizerMenuEntry _menu = new VoiceVisualizerMenuEntry();
	VoiceVisualizerNet _net;
	string _position = "";
	bool _right = true;
	bool _bottom = true;
	float _vitals = -1f;

	/// <summary>
	/// Makes this player's HUD if it isn't there. A dedicated server gets none: it only learns that it is one when its
	/// network starts, after the scene, so one made before that goes again.
	/// </summary>
	public static void Ensure( Scene scene )
	{
		if ( scene is null || scene.IsEditor ) return;
		// Networking.IsDedicatedServer would also be true for the players on it
		var server = Connection.Local is not null && Connection.Local.IsDedicatedServer;
		foreach ( var hud in scene.GetAllComponents<VoiceVisualizerHud>() )
		{
			if ( !hud.IsValid() || hud.GameObject.IsDestroyed ) continue;
			if ( server ) hud.GameObject.Destroy();
			return;
		}

		if ( server ) return;
		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked | GameObjectFlags.Hidden;
		holder.NetworkMode = NetworkMode.Never;
		var screen = holder.Components.Create<ScreenPanel>();
		screen.ZIndex = 700;
		holder.Components.Create<VoiceVisualizerHud>();
	}

	protected override void OnTreeFirstBuilt()
	{
		Fill( Panel );
		// The bars over heads lie behind the cards
		_worldLayer = Panel.AddChild<Sandbox.UI.Panel>();
		Fill( _worldLayer );
		_stack = Panel.AddChild<Sandbox.UI.Panel>();
		_stack.Style.Position = PositionMode.Absolute;
		_stack.Style.PointerEvents = PointerEvents.None;
		_stack.Style.RowGap = Length.Pixels( 4f );
	}

	static void Fill( Sandbox.UI.Panel panel )
	{
		panel.Style.Position = PositionMode.Absolute;
		panel.Style.Left = Length.Pixels( 0f );
		panel.Style.Top = Length.Pixels( 0f );
		panel.Style.Width = Length.Percent( 100f );
		panel.Style.Height = Length.Percent( 100f );
		panel.Style.PointerEvents = PointerEvents.None;
	}

	protected override void OnUpdate()
	{
		if ( _stack is null ) return;
		if ( !_net.IsValid() )
		{
			_net = VoiceVisualizerNet.Find( Scene );
			if ( _net is null ) return;
		}

		_glow.Observe( RealTime.Delta );
		_menu.Follow( Scene, _net );
		var config = _net.CurrentConfig();
		_nameplates.Sync( Scene, config.Enabled );
		var speakers = _feed.Speakers;
		if ( !config.Enabled )
		{
			if ( speakers.Count > 0 ) HideAll();
			return;
		}

		_feed.Scan( Scene, config, _net );
		if ( speakers.Count == 0 ) return;
		if ( !Hud.IsVisible( HudElement.Notices ) )
		{
			HideAll();
			return;
		}

		ApplyPosition( config.Position );
		var interval = speakers.Count >= Crowd ? DrawSeconds * 2f : DrawSeconds;
		var bloom = _glow.Shows( config.Glow );
		var camera = Scene.Camera;
		var worldBars = config.WorldBars && camera.IsValid() && Hud.IsVisible( HudElement.Nameplates );
		var dt = RealTime.Delta;
		for ( var i = speakers.Count - 1; i >= 0; i-- )
		{
			var speaker = speakers[i];
			// Null for someone whose cards are off
			var look = _net.ConfigFor( speaker.SteamId );
			if ( look is null || !_feed.Read( speaker, look, _net ) )
			{
				if ( speaker.Card is not null ) speaker.Card.Hide();
				_feed.Remove( i );
				continue;
			}

			_feed.Place( Scene, speaker, camera, look );
			if ( speaker.Card is null ) speaker.Card = FreeCard();
			speaker.Card.Show( speaker, look, dt, interval, (i % 4) * 0.25f, bloom, _right );
			if ( worldBars && speaker.InView )
				speaker.Card.ShowWorldBar( _worldLayer, camera.PointToScreenPixels( speaker.Head ) * Panel.ScaleFromScreen, speaker, look.Scale );
			else speaker.Card.HideWorldBar();
		}
	}

	VoiceVisualizerCard FreeCard()
	{
		for ( var i = 0; i < _cards.Count; i++ )
		{
			if ( !_cards[i].Taken ) return _cards[i];
		}

		var card = new VoiceVisualizerCard( _stack );
		_cards.Add( card );
		return card;
	}

	void HideAll()
	{
		var speakers = _feed.Speakers;
		for ( var i = speakers.Count - 1; i >= 0; i-- )
		{
			if ( speakers[i].Card is not null ) speakers[i].Card.Hide();
			_feed.Remove( i );
		}
	}

	protected override void OnDisabled()
	{
		HideAll();
		_nameplates.Sync( Scene, false );
		_menu.Remove();
	}

	protected override void OnDestroy()
	{
		for ( var i = 0; i < _cards.Count; i++ ) _cards[i].Dispose();
		_cards.Clear();
	}

	void ApplyPosition( string position )
	{
		if ( position != _position )
		{
			_position = position;
			_vitals = -1f;
			_bottom = position == VoiceVisualizerConfig.PositionBottomRight || position == VoiceVisualizerConfig.PositionBottomLeft;
			_right = position == VoiceVisualizerConfig.PositionBottomRight || position == VoiceVisualizerConfig.PositionTopRight;
			var margin = Hud.MarginLength;
			_stack.Style.Left = _right ? null : margin;
			_stack.Style.Right = _right ? margin : null;
			_stack.Style.Top = _bottom ? null : margin;
			if ( !_bottom ) _stack.Style.Bottom = null;
			_stack.Style.FlexDirection = _bottom ? FlexDirection.ColumnReverse : FlexDirection.Column;
			_stack.Style.AlignItems = _right ? Align.FlexEnd : Align.FlexStart;
		}

		if ( !_bottom ) return;
		var vitals = Hud.VitalsTop * Panel.ScaleFromScreen;
		if ( MathF.Abs( vitals - _vitals ) <= 0.5f ) return;
		_vitals = vitals;
		_stack.Style.Bottom = Length.Pixels( vitals );
	}
}
