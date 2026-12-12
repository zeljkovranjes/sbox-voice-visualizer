/// <summary>
/// Paints the column-per-sample styles from the live loudness history: <c>led</c> (segmented meter, solid core
/// with segment caps up to the held peak), <c>glow</c> (mirrored bars with a halo at the held peak), <c>needles</c>
/// (tapered spikes) and <c>dots</c> (rows of dots lifted by the history, top rows the most).
/// </summary>
public sealed class VoiceVisualizerBlockPainter
{
	const int LedSegments = 6;
	const int DotRows = 7;

	Vector2[] _diamond = new Vector2[4];
	Color[] _rowColors = new Color[DotRows];

	public static bool Handles( string style )
	{
		return style == VoiceVisualizerStyles.Led || style == VoiceVisualizerStyles.Glow
			|| style == VoiceVisualizerStyles.Needles || style == VoiceVisualizerStyles.Dots;
	}

	public void Paint(
		Bitmap bitmap,
		int width,
		int height,
		VoiceVisualizerWaveform waveform,
		string style,
		int cols,
		Color[] primary,
		Color[] secondary,
		float pad )
	{
		if ( waveform.PeakLevel < VoiceVisualizerDotLayout.ActiveThreshold && !HasPeaks( waveform, cols ) ) return;

		if ( style == VoiceVisualizerStyles.Led ) PaintLed( bitmap, width, height, waveform, style, cols, primary, secondary, pad );
		else if ( style == VoiceVisualizerStyles.Glow ) PaintGlow( bitmap, width, height, waveform, style, cols, primary, pad );
		else if ( style == VoiceVisualizerStyles.Needles ) PaintNeedles( bitmap, width, height, waveform, cols, primary, pad );
		else PaintDots( bitmap, width, height, waveform, style, cols, pad );
	}

	void PaintLed( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, string style, int cols, Color[] primary, Color[] secondary, float pad )
	{
		var pitch = (width - pad * 2f) / cols;
		var half = height * 0.5f - pad;
		var cy = height * 0.5f;
		var cell = half / LedSegments;
		var gap = MathF.Max( 1f, cell * 0.24f );
		var barW = pitch * 0.72f;

		for ( var c = 0; c < cols; c++ )
		{
			var level = waveform.ColumnLevel( c );
			var top = MathF.Max( level, waveform.ColumnPeak( c ) );
			if ( top < VoiceVisualizerDotLayout.ActiveThreshold ) continue;

			var x = pad + c * pitch + (pitch - barW) * 0.5f;

			// Solid core: the lower 72% of the live level
			var core = level * 0.72f * half;
			if ( core > 0.5f )
			{
				bitmap.SetFill( primary[c] );
				bitmap.DrawRect( new Rect( x, cy - core, barW, core * 2f ) );
			}

			// Segment caps from the core up to the live level or the held peak, whichever is higher
			var capTop = top * half;
			var first = (int)MathF.Ceiling( core / cell - 0.001f );
			bitmap.SetFill( secondary[c] );
			for ( var s = first; s < LedSegments; s++ )
			{
				if ( s * cell + cell * 0.35f > capTop ) break;
				var segH = cell - gap;
				bitmap.DrawRect( new Rect( x, cy - (s + 1) * cell + gap * 0.5f, barW, segH ) );
				bitmap.DrawRect( new Rect( x, cy + s * cell + gap * 0.5f, barW, segH ) );
			}
		}

		DrawCentreLine( bitmap, width, height, waveform, cols, pad, VoiceVisualizerStylePalette.Accent( style ) );
	}

	void PaintGlow( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, string style, int cols, Color[] primary, float pad )
	{
		var pitch = (width - pad * 2f) / cols;
		var half = height * 0.5f - pad;
		var cy = height * 0.5f;
		var barW = pitch * 0.56f;
		var haloW = pitch * 0.96f;

		for ( var c = 0; c < cols; c++ )
		{
			var level = waveform.ColumnLevel( c );
			var peak = MathF.Max( level, waveform.ColumnPeak( c ) );
			if ( peak < VoiceVisualizerDotLayout.ActiveThreshold ) continue;

			var cx = pad + (c + 0.5f) * pitch;
			var haloH = MathF.Min( half, peak * half * 1.12f );
			bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( primary[c], 0.26f ) );
			bitmap.DrawRect( new Rect( cx - haloW * 0.5f, cy - haloH, haloW, haloH * 2f ) );

			var barH = level * half;
			if ( barH > 0.5f )
			{
				bitmap.SetFill( primary[c] );
				bitmap.DrawRect( new Rect( cx - barW * 0.5f, cy - barH, barW, barH * 2f ) );
			}
		}

		DrawCentreLine( bitmap, width, height, waveform, cols, pad, VoiceVisualizerStylePalette.Accent( style ) );
	}

	void PaintNeedles( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, int cols, Color[] primary, float pad )
	{
		var pitch = (width - pad * 2f) / cols;
		var half = height * 0.5f - pad;
		var cy = height * 0.5f;
		var halfW = MathF.Max( 0.8f, pitch * 0.26f );

		for ( var c = 0; c < cols; c++ )
		{
			var level = waveform.ColumnLevel( c );
			if ( level < VoiceVisualizerDotLayout.ActiveThreshold ) continue;

			var cx = pad + (c + 0.5f) * pitch;
			var h = level * half;
			_diamond[0] = new Vector2( cx, cy - h );
			_diamond[1] = new Vector2( cx + halfW, cy );
			_diamond[2] = new Vector2( cx, cy + h );
			_diamond[3] = new Vector2( cx - halfW, cy );
			bitmap.SetFill( primary[c] );
			bitmap.DrawPolygon( _diamond );
		}
	}

	void PaintDots( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, string style, int cols, float pad )
	{
		var pitch = (width - pad * 2f) / cols;
		var rowGap = (height - pad * 2f) / DotRows;
		var lift = (height - pad * 2f) * 0.42f;
		var radius = MathF.Max( 0.9f, MathF.Min( pitch * 0.3f, rowGap * 0.3f ) );
		for ( var r = 0; r < DotRows; r++ ) _rowColors[r] = VoiceVisualizerStylePalette.Layer( style, r, DotRows );

		for ( var c = 0; c < cols; c++ )
		{
			var level = waveform.ColumnLevel( c );
			if ( level < VoiceVisualizerDotLayout.ActiveThreshold ) continue;

			var cx = pad + (c + 0.5f) * pitch;
			for ( var r = 0; r < DotRows; r++ )
			{
				var weight = 1f - r / (float)(DotRows - 1) * 0.6f;
				var y = pad + rowGap * (r + 0.5f) - level * lift * weight;
				if ( y < pad + radius ) y = pad + radius;
				bitmap.SetFill( _rowColors[r] );
				bitmap.DrawCircle( cx, y, radius );
			}
		}
	}

	/// <summary>Thin centre line across the columns that are sounding (live or held).</summary>
	static void DrawCentreLine( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, int cols, float pad, Color color )
	{
		var first = -1;
		var last = -1;
		for ( var c = 0; c < cols; c++ )
		{
			if ( MathF.Max( waveform.ColumnLevel( c ), waveform.ColumnPeak( c ) ) < VoiceVisualizerDotLayout.ActiveThreshold ) continue;
			if ( first < 0 ) first = c;
			last = c;
		}

		if ( first < 0 ) return;
		var pitch = (width - pad * 2f) / cols;
		var cy = height * 0.5f;
		bitmap.SetPen( color, MathF.Max( 1f, height / 60f ) );
		bitmap.DrawLine( new Vector2( pad + first * pitch, cy ), new Vector2( pad + (last + 1) * pitch, cy ) );
	}

	static bool HasPeaks( VoiceVisualizerWaveform waveform, int cols )
	{
		for ( var c = 0; c < cols; c++ )
		{
			if ( waveform.ColumnPeak( c ) >= VoiceVisualizerDotLayout.ActiveThreshold ) return true;
		}

		return false;
	}
}
