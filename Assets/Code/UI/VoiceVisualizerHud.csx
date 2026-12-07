/// <summary>
/// Client-side HUD overlay hosting pooled <see cref="VoiceVisualizerCard"/> instances for every active speaker.
/// Costs near zero when nobody is talking: no bitmaps render and the stack panel stays hidden.
/// </summary>
public sealed class VoiceVisualizerHud : PanelComponent
{
	public const string ObjectName = "Voice Visualizer HUD";
	const float RedrawIntervalSeconds = 1f / 30f;
	const float MarginHorizontal = 24f;
	const float MarginTop = 24f;
	const float MarginBottom = 112f; // Clears Sandbox's bottom-right vitals/ammo cluster

	Sandbox.UI.Panel _stack;
	List<VoiceVisualizerCard> _cards = new List<VoiceVisualizerCard>();
	VoiceVisualizerVoiceFeed _feed = new VoiceVisualizerVoiceFeed();
	VoiceVisualizerConfig _fallbackConfig = new VoiceVisualizerConfig();

	string _appliedPosition = "";
	bool _stackVisible;
	float _redrawAccum;

	/// <summary>Ensures this client has one non-networked <see cref="VoiceVisualizerHud"/> on a <see cref="ScreenPanel"/>.</summary>
	public static GameObject Ensure( Scene scene )
	{
		if ( scene is null || scene.IsEditor ) return null;
		foreach ( var hud in scene.GetAllComponents<VoiceVisualizerHud>() )
		{
			if ( hud.IsValid() && !hud.GameObject.IsDestroyed ) return hud.GameObject;
		}

		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked | GameObjectFlags.Hidden;
		holder.NetworkMode = NetworkMode.Never;
		var screen = holder.Components.Create<ScreenPanel>();
		screen.ZIndex = 700;
		holder.Components.Create<VoiceVisualizerHud>();
		return holder;
	}

	protected override void OnTreeFirstBuilt()
	{
		var root = Panel;
		root.Style.Position = PositionMode.Absolute;
		root.Style.Left = Length.Percent( 0f );
		root.Style.Top = Length.Percent( 0f );
		root.Style.Width = Length.Percent( 100f );
		root.Style.Height = Length.Percent( 100f );
		root.Style.PointerEvents = PointerEvents.None;

		_stack = root.AddChild<Sandbox.UI.Panel>();
		_stack.Style.Position = PositionMode.Absolute;
		_stack.Style.PointerEvents = PointerEvents.None;
		_stack.Style.Gap = Length.Pixels( 8f );
		_stack.Style.Display = DisplayMode.None;
	}

	protected override void OnUpdate()
	{
		if ( _stack is null ) return;

		var net = VoiceVisualizerNet.Find( Scene );
		var config = net is not null ? net.CurrentConfig() : _fallbackConfig;

		_feed.SyncDefaultHud( Scene, config );

		if ( !config.Enabled )
		{
			HideAll();
			return;
		}

		ApplyPosition( config.Position );

		var speakers = _feed.Collect( Scene, config, net );
		if ( speakers.Count == 0 )
		{
			HideAll();
			return;
		}

		if ( !_stackVisible )
		{
			_stackVisible = true;
			_stack.Style.Display = DisplayMode.Flex;
			// Force immediate redraw on the first frame someone starts talking
			_redrawAccum = RedrawIntervalSeconds;
		}

		_redrawAccum += Time.Delta;
		var redraw = _redrawAccum >= RedrawIntervalSeconds;
		if ( redraw )
		{
			_redrawAccum = 0f;
		}

		for ( var i = 0; i < speakers.Count; i++ )
		{
			EnsureCardPool( i + 1 );
			_cards[i].UpdateSpeaker( speakers[i], config, Time.Delta, redraw );
		}

		for ( var i = speakers.Count; i < _cards.Count; i++ )
		{
			_cards[i].Hide();
		}
	}

	protected override void OnDestroy()
	{
		_feed.RestoreDefaultHud( Scene );
		for ( var i = 0; i < _cards.Count; i++ )
		{
			_cards[i].Dispose();
		}

		_cards.Clear();
	}

	void EnsureCardPool( int needed )
	{
		while ( _cards.Count < needed && _cards.Count < VoiceVisualizerVoiceFeed.MaxSpeakers )
		{
			_cards.Add( new VoiceVisualizerCard( _stack ) );
		}
	}

	void HideAll()
	{
		if ( !_stackVisible ) return;
		_stackVisible = false;
		_stack.Style.Display = DisplayMode.None;
		for ( var i = 0; i < _cards.Count; i++ )
		{
			_cards[i].Hide();
		}
	}

	void ApplyPosition( string position )
	{
		var normalized = VoiceVisualizerConfig.NormalizePosition( position );
		if ( normalized == _appliedPosition ) return;
		_appliedPosition = normalized;

		var isBottom = normalized == VoiceVisualizerConfig.PositionBottomRight || normalized == VoiceVisualizerConfig.PositionBottomLeft;
		var isRight = normalized == VoiceVisualizerConfig.PositionBottomRight || normalized == VoiceVisualizerConfig.PositionTopRight;

		_stack.Style.Left = isRight ? null : Length.Pixels( MarginHorizontal );
		_stack.Style.Right = isRight ? Length.Pixels( MarginHorizontal ) : null;
		_stack.Style.Top = isBottom ? null : Length.Pixels( MarginTop );
		_stack.Style.Bottom = isBottom ? Length.Pixels( MarginBottom ) : null;
		_stack.Style.FlexDirection = isBottom ? FlexDirection.ColumnReverse : FlexDirection.Column;
		_stack.Style.AlignItems = isRight ? Align.FlexEnd : Align.FlexStart;
	}
}
