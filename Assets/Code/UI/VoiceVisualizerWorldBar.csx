/// <summary>
/// One pooled diegetic overhead visualizer strip projected above a talking remote player's head in screen space.
/// Renders with a fully transparent background (no dark box or border) and stays completely hidden until the speaker
/// produces active voice energy. Shares the speaker's already-computed <see cref="VoiceVisualizerWaveform"/> from
/// <see cref="VoiceVisualizerCard"/> for zero duplicate audio processing and frame-locked HUD/world sync.
/// </summary>
public sealed class VoiceVisualizerWorldBar
{
	const float BaseWidth = 92f;
	const float BaseHeight = 20f; // Exact 184:40 (2x) aspect ratio -> perfect circles, zero stretching

	Sandbox.UI.Panel _root;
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
		_root.Style.Set( "transform", "translate( -50%, -100% )" );
		_root.Style.PointerEvents = PointerEvents.None;
		_root.Style.Display = DisplayMode.None;

		_canvas = _root.AddChild<Sandbox.UI.Image>();
		_canvas.Texture = _renderer.Texture;
		_canvas.Style.Width = Length.Percent( 100f );
		_canvas.Style.Height = Length.Percent( 100f );
		_canvas.Style.BackgroundSizeX = Length.Percent( 100f );
		_canvas.Style.BackgroundSizeY = Length.Percent( 100f );
		_canvas.Style.PointerEvents = PointerEvents.None;
	}

	/// <summary>Projects and updates this overhead bar for one visible world-space speaker.</summary>
	public void UpdateWorld(
		Vector2 screenPos,
		VoiceVisualizerSpeakerSample sample,
		VoiceVisualizerWaveform waveform,
		VoiceVisualizerConfig config,
		float now,
		bool redraw,
		int glowLevel )
	{
		if ( waveform is null || waveform.PeakLevel < VoiceVisualizerDotLayout.ActiveThreshold )
		{
			Hide();
			return;
		}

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
			var halfRows = Math.Min( config.HalfRows, 4 );
			_renderer.Render( waveform, config.Style, waveform.Columns, halfRows, config.PeakHold, false, now, 0f, 2f, glowLevel, config.Tint );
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
