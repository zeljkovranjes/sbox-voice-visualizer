/// <summary>
/// Client-side HUD overlay hosting pooled <see cref="VoiceVisualizerCard"/> rows for every active speaker plus
/// optional diegetic <see cref="VoiceVisualizerWorldBar"/> strips projected above visible remote speakers.
/// Matches Sandbox's built-in <c>Voices</c> HUD placement (right deadzone margin, stacked above vitals, 4px gap) and
/// respects <c>Hud.IsVisible( HudElement.Voices )</c>. Costs near zero when nobody is talking.
/// </summary>
public sealed class VoiceVisualizerHud : PanelComponent
{
	public const string ObjectName = "Voice Visualizer HUD";
	const float FastRedrawIntervalSeconds = 1f / 60f;
	const float CrowdRedrawIntervalSeconds = 1f / 30f;
	const int CrowdSpeakerThreshold = 5;

	Sandbox.UI.Panel _worldLayer;
	Sandbox.UI.Panel _stack;
	List<VoiceVisualizerCard> _cards = new List<VoiceVisualizerCard>();
	List<VoiceVisualizerWorldBar> _worldBars = new List<VoiceVisualizerWorldBar>();
	VoiceVisualizerVoiceFeed _feed = new VoiceVisualizerVoiceFeed();
	VoiceVisualizerConfig _fallbackConfig = new VoiceVisualizerConfig();

	string _appliedPosition = "";
	bool _isRightCorner = true;
	float _appliedStackBottom = -1f;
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

		// World-space overhead visualizer layer sits behind the anchored HUD stack
		_worldLayer = root.AddChild<Sandbox.UI.Panel>();
		_worldLayer.Style.Position = PositionMode.Absolute;
		_worldLayer.Style.Left = Length.Percent( 0f );
		_worldLayer.Style.Top = Length.Percent( 0f );
		_worldLayer.Style.Width = Length.Percent( 100f );
		_worldLayer.Style.Height = Length.Percent( 100f );
		_worldLayer.Style.PointerEvents = PointerEvents.None;

		_stack = root.AddChild<Sandbox.UI.Panel>();
		_stack.Style.Position = PositionMode.Absolute;
		_stack.Style.PointerEvents = PointerEvents.None;
		_stack.Style.RowGap = Length.Pixels( 4f );
		_stack.Style.Display = DisplayMode.None;
	}

	protected override void OnUpdate()
	{
		if ( _stack is null ) return;

		var net = VoiceVisualizerNet.Find( Scene );
		var config = net is not null ? net.CurrentConfig() : _fallbackConfig;

		_feed.SyncDefaultHud( Scene, config );

		if ( !config.Enabled || !Hud.IsVisible( HudElement.Voices ) )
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

		var redrawInterval = speakers.Count >= CrowdSpeakerThreshold ? CrowdRedrawIntervalSeconds : FastRedrawIntervalSeconds;

		if ( !_stackVisible )
		{
			_stackVisible = true;
			_stack.Style.Display = DisplayMode.Flex;
			// Force immediate redraw on the first frame someone starts talking
			_redrawAccum = redrawInterval;
		}

		_redrawAccum += Time.Delta;
		var redraw = _redrawAccum >= redrawInterval;
		if ( redraw )
		{
			_redrawAccum = 0f;
		}

		var now = RealTime.Now;
		var camera = Scene.Camera;
		var canShowWorld = config.WorldBars && camera is not null && camera.IsValid() && Hud.IsVisible( HudElement.Nameplates );
		var scaleFromScreen = Panel.ScaleFromScreen;
		var worldUsed = 0;

		for ( var i = 0; i < speakers.Count; i++ )
		{
			var sample = speakers[i];
			EnsureCardPool( i + 1 );
			var card = _cards[i];
			card.UpdateSpeaker( sample, config, Time.Delta, now, _isRightCorner, redraw );

			if ( canShowWorld && sample.HasWorldPosition && sample.IsVisibleInWorld && !sample.IsLocal && !sample.IsDemo )
			{
				var screen = camera.PointToScreenPixels( sample.HeadWorldPosition ) * scaleFromScreen;
				EnsureWorldBarPool( worldUsed + 1 );
				_worldBars[worldUsed].UpdateWorld( screen, sample, card.Waveform, config, now, redraw );
				worldUsed++;
			}
		}

		for ( var i = speakers.Count; i < _cards.Count; i++ )
		{
			_cards[i].Hide();
		}

		for ( var i = worldUsed; i < _worldBars.Count; i++ )
		{
			_worldBars[i].Hide();
		}
	}

	protected override void OnDisabled()
	{
		HideAll();
		_feed.RestoreDefaultHud();
	}

	protected override void OnDestroy()
	{
		_feed.RestoreDefaultHud();
		for ( var i = 0; i < _cards.Count; i++ )
		{
			_cards[i].Dispose();
		}

		for ( var i = 0; i < _worldBars.Count; i++ )
		{
			_worldBars[i].Dispose();
		}

		_cards.Clear();
		_worldBars.Clear();
	}

	void EnsureCardPool( int needed )
	{
		while ( _cards.Count < needed && _cards.Count < VoiceVisualizerVoiceFeed.MaxSpeakers )
		{
			_cards.Add( new VoiceVisualizerCard( _stack ) );
		}
	}

	void EnsureWorldBarPool( int needed )
	{
		while ( _worldBars.Count < needed && _worldBars.Count < VoiceVisualizerVoiceFeed.MaxSpeakers )
		{
			_worldBars.Add( new VoiceVisualizerWorldBar( _worldLayer ) );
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

		for ( var i = 0; i < _worldBars.Count; i++ )
		{
			_worldBars[i].Hide();
		}
	}

	void ApplyPosition( string position )
	{
		var normalized = VoiceVisualizerConfig.NormalizePosition( position );
		var isBottom = normalized == VoiceVisualizerConfig.PositionBottomRight || normalized == VoiceVisualizerConfig.PositionBottomLeft;

		if ( normalized != _appliedPosition )
		{
			_appliedPosition = normalized;
			_appliedStackBottom = -1f;

			_isRightCorner = normalized == VoiceVisualizerConfig.PositionBottomRight || normalized == VoiceVisualizerConfig.PositionTopRight;
			var margin = Hud.MarginLength;

			_stack.Style.Left = _isRightCorner ? null : margin;
			_stack.Style.Right = _isRightCorner ? margin : null;
			_stack.Style.Top = isBottom ? null : margin;
			if ( !isBottom ) _stack.Style.Bottom = null;
			_stack.Style.FlexDirection = isBottom ? FlexDirection.ColumnReverse : FlexDirection.Column;
			_stack.Style.AlignItems = _isRightCorner ? Align.FlexEnd : Align.FlexStart;
		}

		if ( isBottom )
		{
			var bottomPx = Hud.StackBottom * Panel.ScaleFromScreen;
			if ( MathF.Abs( bottomPx - _appliedStackBottom ) > 0.5f )
			{
				_appliedStackBottom = bottomPx;
				_stack.Style.Bottom = Length.Pixels( bottomPx );
			}
		}
	}
}
