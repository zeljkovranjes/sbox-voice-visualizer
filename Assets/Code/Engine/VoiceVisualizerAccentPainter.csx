/// <summary>
/// Paints the four compact magenta styles inside a region that starts <c>left</c> pixels in (clear of the name on a
/// full-width card):
/// <list type="bullet">
/// <item><c>scroll</c>: thin mirrored bars of the loudness history, the newest at the right edge, scrolling toward
/// the name and fading out before it.</item>
/// <item><c>scope</c>: one glowing line of how much louder or quieter the voice is than a moment before, under a Hann
/// window so both ends stay pinned to the centre and only the middle moves.</item>
/// <item><c>phase</c>: two sine waves, 3.5 cycles across, the second a quarter cycle behind at 30% opacity. Their
/// height is the loudness history and they move by how much the speaker has said; the sine shape itself is drawn.</item>
/// <item><c>vu</c>: a row of 16 dashes lit left to right by the current loudness, with the held peak lit pink to white.</item>
/// </list>
/// </summary>
public sealed class VoiceVisualizerAccentPainter
{
	const float ScrollFade = 0.28f;
	const int ScopePoints = 72;
	const int PhasePoints = 96;
	const float PhaseCycles = 3.5f;
	const int VuDashes = 16;

	Vector2[] _scope = new Vector2[ScopePoints];
	Vector2[] _phaseFront = new Vector2[PhasePoints];
	Vector2[] _phaseBack = new Vector2[PhasePoints];

	public static bool Handles( string style ) => VoiceVisualizerStyles.KeepsClearOfName( style );

	/// <summary>
	/// <paramref name="pixel"/> is canvas pixels per screen pixel, so the 2px bars and lines stay 2px whatever the
	/// canvas resolution.
	/// </summary>
	public void Paint(
		Bitmap bitmap,
		int width,
		int height,
		VoiceVisualizerWaveform waveform,
		string style,
		int cols,
		Color[] primary,
		float left,
		float pad,
		float pixel )
	{
		var right = width - pad;
		if ( right - left < 8f ) return;

		if ( style == VoiceVisualizerStyles.Scroll ) PaintScroll( bitmap, height, waveform, style, left, right, pad, pixel );
		else if ( style == VoiceVisualizerStyles.Scope ) PaintScope( bitmap, height, waveform, style, cols, left, right, pad, pixel );
		else if ( style == VoiceVisualizerStyles.Phase ) PaintPhase( bitmap, height, waveform, style, left, right, pad, pixel );
		else PaintVu( bitmap, height, waveform, style, left, right, pixel );
	}

	void PaintScroll( Bitmap bitmap, int height, VoiceVisualizerWaveform waveform, string style, float left, float right, float pad, float pixel )
	{
		var barW = 2f * pixel;
		var pitch = barW + 1.5f * pixel;
		var count = (int)((right - left) / pitch);
		if ( count < 2 ) return;
		var cy = height * 0.5f;
		var half = height * 0.5f - pad;

		for ( var i = 0; i < count; i++ )
		{
			// i = 0 is the rightmost bar, the newest sound; older sound sits further left
			var age = i / (float)(count - 1);
			var level = waveform.WaveAt( age );
			if ( level < VoiceVisualizerDotLayout.ActiveThreshold ) continue;

			var fade = age > 1f - ScrollFade ? (1f - age) / ScrollFade : 1f;
			var x = right - barW - i * pitch;
			var h = MathF.Max( pixel, level * half );
			bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( VoiceVisualizerStylePalette.Primary( style, age ), fade ) );
			bitmap.DrawRect( new Rect( x, cy - h, barW, h * 2f ) );
		}
	}

	void PaintScope( Bitmap bitmap, int height, VoiceVisualizerWaveform waveform, string style, int cols, float left, float right, float pad, float pixel )
	{
		if ( waveform.PeakLevel < VoiceVisualizerDotLayout.ActiveThreshold ) return;

		var cy = height * 0.5f;
		var half = height * 0.5f - pad - pixel;
		var span = right - left;
		var delay = Math.Max( 1, cols / 10 ) / (float)Math.Max( 1, cols - 1 );

		for ( var i = 0; i < ScopePoints; i++ )
		{
			var t = i / (float)(ScopePoints - 1);
			var window = 0.5f - 0.5f * MathF.Cos( t * MathF.PI * 2f );
			var change = waveform.WaveAt( t * (1f - delay) ) - waveform.WaveAt( t * (1f - delay) + delay );
			var y = cy - MathF.Max( -1f, MathF.Min( 1f, change * 1.6f ) ) * window * half;
			_scope[i] = new Vector2( left + span * t, y );
		}

		var color = VoiceVisualizerStylePalette.Primary( style, 0.5f );
		bitmap.SetPen( VoiceVisualizerPalette.WithAlpha( color, 0.28f ), 5f * pixel );
		bitmap.DrawLines( _scope );
		bitmap.SetPen( VoiceVisualizerStylePalette.Accent( style ), 1.75f * pixel );
		bitmap.DrawLines( _scope );
	}

	void PaintPhase( Bitmap bitmap, int height, VoiceVisualizerWaveform waveform, string style, float left, float right, float pad, float pixel )
	{
		if ( waveform.PeakLevel < VoiceVisualizerDotLayout.ActiveThreshold ) return;

		var cy = height * 0.5f;
		var half = height * 0.5f - pad - pixel;
		var span = right - left;

		// 1.5 turns per unit of loudness-seconds; 10000 units (the travel's wrap) is a whole number of turns
		var travel = waveform.VoiceTravel * MathF.PI * 3f;
		for ( var i = 0; i < PhasePoints; i++ )
		{
			var t = i / (float)(PhasePoints - 1);
			var level = waveform.WaveAt( t );
			var angle = t * PhaseCycles * MathF.PI * 2f - travel;
			var x = left + span * t;
			_phaseFront[i] = new Vector2( x, cy - MathF.Sin( angle ) * level * half );
			_phaseBack[i] = new Vector2( x, cy - MathF.Sin( angle - MathF.PI * 0.5f ) * level * half );
		}

		bitmap.SetPen( VoiceVisualizerPalette.WithAlpha( VoiceVisualizerStylePalette.Secondary( style, 0.5f ), 0.3f ), 2f * pixel );
		bitmap.DrawLines( _phaseBack );
		bitmap.SetPen( VoiceVisualizerStylePalette.Primary( style, 0.5f ), 2f * pixel );
		bitmap.DrawLines( _phaseFront );
	}

	void PaintVu( Bitmap bitmap, int height, VoiceVisualizerWaveform waveform, string style, float left, float right, float pixel )
	{
		var dashW = 2f * pixel;
		var dashH = MathF.Min( 12f * pixel, height * 0.8f );
		var pitch = (right - left) / VuDashes;
		var top = (height - dashH) * 0.5f;
		var lit = waveform.SmoothedAmplitude * VuDashes;
		var peak = (int)MathF.Ceiling( MathF.Max( waveform.ColumnPeak( 0 ), waveform.SmoothedAmplitude ) * VuDashes ) - 1;

		for ( var i = 0; i < VuDashes; i++ )
		{
			var x = left + pitch * (i + 0.5f) - dashW * 0.5f;
			var u = i / (float)(VuDashes - 1);
			var color = VoiceVisualizerStylePalette.Primary( style, u );
			if ( i < lit )
			{
				// The loudest dashes run from hot pink toward white
				if ( u > 0.7f ) color = VoiceVisualizerPalette.Brighten( color, (u - 0.7f) * 2.2f );
				bitmap.SetFill( color );
			}
			else if ( i == peak )
			{
				bitmap.SetFill( VoiceVisualizerPalette.Brighten( color, 0.55f ) );
			}
			else
			{
				bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( color, 0.14f ) );
			}

			bitmap.DrawRect( new Rect( x, top, dashW, dashH ) );
		}
	}
}
