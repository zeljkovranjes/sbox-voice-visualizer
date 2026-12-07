/// <summary>
/// One pooled diegetic overhead visualizer strip projected above a talking remote player's head in screen space.
/// Shares the speaker's already-computed <see cref="VoiceVisualizerWaveform"/> from <see cref="VoiceVisualizerCard"/>
/// so there is zero duplicate audio processing and frame-locked sync between HUD and world view.
/// </summary>
public sealed class VoiceVisualizerWorldBar
{
	const float BaseWidth = 96f;
	const float BaseHeight = 24f;
	const float BasePad = 2f;

	Sandbox.UI.Panel _root;
	Sandbox.UI.Panel _well;
	Sandbox.UI.Image _canvas;
	VoiceVisualizerBitmapRenderer _renderer;

	bool _visible;
	float _appliedWidth = -1f;
	float _appliedOpacity = -1f;

	public VoiceVisualizerWorldBar( Sandbox.UI.Panel parent )
	{
		_renderer = new VoiceVisualizerBitmapRenderer(
			VoiceVisualizerBitmapRenderer.WorldCanvasWidth,
			VoiceVisualizerBitmapRenderer.WorldCanvasHeight );

		_root = parent.AddChild<Sandbox.UI.Panel>();
		_root.Style.Position = PositionMode.Absolute;
		_root.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWorldBar();
		_root.Style.BorderWidth = Length.Pixels( 1f );
		_root.Style.BorderColor = VoiceVisualizerPalette.LineOutline();
		_root.Style.PaddingLeft = Length.Pixels( BasePad );
		_root.Style.PaddingRight = Length.Pixels( BasePad );
		_root.Style.PaddingTop = Length.Pixels( BasePad );
		_root.Style.PaddingBottom = Length.Pixels( BasePad );
		_root.Style.Set( "transform", "translate( -50%, -100% )" );
		_root.Style.PointerEvents = PointerEvents.None;
		_root.Style.Display = DisplayMode.None;

		_well = _root.AddChild<Sandbox.UI.Panel>();
		_well.Style.Width = Length.Percent( 100f );
		_well.Style.Height = Length.Percent( 100f );
		_well.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWell();

		_canvas = _well.AddChild<Sandbox.UI.Image>();
		_canvas.Texture = _renderer.Texture;
		_canvas.Style.Width = Length.Percent( 100f );
		_canvas.Style.Height = Length.Percent( 100f );
		_canvas.Style.PointerEvents = PointerEvents.None;
	}

	/// <summary>Projects and updates this overhead bar for one visible world-space speaker.</summary>
	public void UpdateWorld(
		Vector2 screenPos,
		VoiceVisualizerSpeakerSample sample,
		VoiceVisualizerWaveform waveform,
		VoiceVisualizerConfig config,
		float now,
		bool redraw )
	{
		var distAlpha = VoiceVisualizerSpatialMath.WorldBarAlpha( sample.Distance, sample.MaxDistance );
		var alpha = distAlpha * sample.FadeAlpha;
		if ( alpha <= 0.02f )
		{
			Hide();
			return;
		}

		var newlyShown = !_visible;
		if ( newlyShown )
		{
			_visible = true;
			_root.Style.Display = DisplayMode.Flex;
		}

		var distScale = VoiceVisualizerSpatialMath.WorldBarScale( sample.Distance, sample.MaxDistance ) * config.Scale;
		var w = MathF.Round( BaseWidth * distScale );
		var h = MathF.Round( BaseHeight * distScale );
		if ( MathF.Abs( w - _appliedWidth ) >= 1f )
		{
			_appliedWidth = w;
			_root.Style.Width = Length.Pixels( w );
			_root.Style.Height = Length.Pixels( h );
		}

		_root.Style.Left = Length.Pixels( screenPos.x );
		_root.Style.Top = Length.Pixels( screenPos.y );

		if ( MathF.Abs( alpha - _appliedOpacity ) > 0.015f )
		{
			_appliedOpacity = alpha;
			_root.Style.Opacity = alpha;
		}

		if ( redraw || newlyShown )
		{
			var cols = Math.Min( waveform.Columns, 24 );
			var halfRows = Math.Min( config.HalfRows, 4 );
			_renderer.Render( waveform, config.Style, cols, halfRows, config.PeakHold, false, now );
		}
	}

	public void Hide()
	{
		if ( !_visible ) return;
		_visible = false;
		_root.Style.Display = DisplayMode.None;
	}

	public void Dispose()
	{
		_renderer.Dispose();
	}
}
