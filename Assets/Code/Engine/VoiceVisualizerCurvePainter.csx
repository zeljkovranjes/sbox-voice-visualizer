/// <summary>
/// Paints the curve styles, every point placed by live voice data:
/// <list type="bullet">
/// <item><c>ribbon</c>, <c>bloom</c>: mirrored filled envelopes of the loudness history; the outer layer is the held
/// peak, the inner layers the live level.</item>
/// <item><c>strings</c>, <c>lens</c>, <c>hills</c>: bundles of lines at fractions of the live viseme spectrum.</item>
/// <item><c>tide</c>: loudness history above the centre line, viseme spectrum below it.</item>
/// <item><c>peaks</c>, <c>skyline</c>: the held spectrum behind the live spectrum, rising from the bottom.</item>
/// <item><c>helix</c>: how much louder or quieter the voice is now than a moment earlier, over three spans, drawn
/// as mirrored strand pairs that cross the centre wherever the loudness turns.</item>
/// <item><c>contour</c>: nested rings whose radius at each angle is the spectrum band at that angle.</item>
/// </list>
/// </summary>
public sealed class VoiceVisualizerCurvePainter
{
	const int SourceLevel = 0;
	const int SourcePeak = 1;
	const int SourceWave = 2;
	const int SourceBand = 3;
	const int StrandCount = 5;
	const int HelixSpans = 3;
	const int ContourRings = 6;
	const int ContourPoints = 72;

	Dictionary<int, Vector2[]> _points = new Dictionary<int, Vector2[]>();
	Vector2[] _quad = new Vector2[4];
	float[] _contourShape = new float[ContourPoints];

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
		if ( cols < 2 ) return;
		var lineWidth = MathF.Max( 2f, height / 30f );

		if ( style == VoiceVisualizerStyles.Ribbon )
		{
			MirrorBand( bitmap, width, height, waveform, cols, pad, SourcePeak, 1f, secondary );
			MirrorBand( bitmap, width, height, waveform, cols, pad, SourceLevel, 0.9f, primary );
		}
		else if ( style == VoiceVisualizerStyles.Bloom )
		{
			MirrorBand( bitmap, width, height, waveform, cols, pad, SourcePeak, 1f, secondary );
			MirrorBand( bitmap, width, height, waveform, cols, pad, SourceLevel, 0.8f, primary );
			MirrorBandSolid( bitmap, width, height, waveform, cols, pad, SourceLevel, 0.34f, VoiceVisualizerStylePalette.Accent( style ) );
		}
		else if ( style == VoiceVisualizerStyles.Strings )
		{
			for ( var k = StrandCount; k >= 1; k-- )
			{
				var f = k / (float)StrandCount;
				Strand( bitmap, width, height, waveform, cols, pad, height * 0.5f, f * 0.7f, 1f, 0.55f, secondary, lineWidth );
				Strand( bitmap, width, height, waveform, cols, pad, height * 0.5f, f, -1f, 1f, primary, lineWidth );
			}
		}
		else if ( style == VoiceVisualizerStyles.Lens )
		{
			for ( var k = StrandCount; k >= 1; k-- )
			{
				var f = k / (float)StrandCount;
				Strand( bitmap, width, height, waveform, cols, pad, height * 0.5f, f, -1f, 1f, primary, lineWidth );
				Strand( bitmap, width, height, waveform, cols, pad, height * 0.5f, f, 1f, 1f, primary, lineWidth );
			}

			ActiveLine( bitmap, width, height, waveform, cols, pad, height * 0.5f, VoiceVisualizerStylePalette.Accent( style ), lineWidth * 0.6f );
		}
		else if ( style == VoiceVisualizerStyles.Hills )
		{
			var baseY = height - pad;
			for ( var k = StrandCount; k >= 1; k-- )
			{
				Strand( bitmap, width, height, waveform, cols, pad, baseY, k / (float)StrandCount * 2f, -1f, 1f, primary, lineWidth );
			}

			ActiveLine( bitmap, width, height, waveform, cols, pad, baseY - lineWidth * 0.5f, primary[cols / 2], lineWidth );
		}
		else if ( style == VoiceVisualizerStyles.Tide )
		{
			PaintTide( bitmap, width, height, waveform, style, cols, pad, lineWidth );
		}
		else if ( style == VoiceVisualizerStyles.Peaks || style == VoiceVisualizerStyles.Skyline )
		{
			PaintPeaks( bitmap, width, height, waveform, style, cols, pad, lineWidth );
		}
		else if ( style == VoiceVisualizerStyles.Helix )
		{
			PaintHelix( bitmap, width, height, waveform, cols, pad, primary, secondary, lineWidth );
		}
		else if ( style == VoiceVisualizerStyles.Contour )
		{
			PaintContour( bitmap, width, height, waveform, style, pad, lineWidth );
		}
	}

	/// <summary>Mirrored filled envelope of one data source, one quad per column so it can carry a horizontal gradient.</summary>
	void MirrorBand( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, int cols, float pad, int source, float scale, Color[] colors )
	{
		var half = height * 0.5f - pad;
		var cy = height * 0.5f;
		for ( var c = 0; c < cols - 1; c++ )
		{
			var a = Value( waveform, source, c ) * scale;
			var b = Value( waveform, source, c + 1 ) * scale;
			if ( a < VoiceVisualizerDotLayout.ActiveThreshold && b < VoiceVisualizerDotLayout.ActiveThreshold ) continue;

			var x0 = X( width, cols, pad, c );
			var x1 = X( width, cols, pad, c + 1 ) + 0.6f;
			_quad[0] = new Vector2( x0, cy - a * half );
			_quad[1] = new Vector2( x1, cy - b * half );
			_quad[2] = new Vector2( x1, cy + b * half );
			_quad[3] = new Vector2( x0, cy + a * half );
			bitmap.SetFill( colors[c] );
			bitmap.DrawPolygon( _quad );
		}
	}

	void MirrorBandSolid( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, int cols, float pad, int source, float scale, Color color )
	{
		var count = cols * 2;
		var pts = Points( count );
		var half = height * 0.5f - pad;
		var cy = height * 0.5f;
		for ( var c = 0; c < cols; c++ )
		{
			var v = Value( waveform, source, c ) * scale;
			var x = X( width, cols, pad, c );
			pts[c] = new Vector2( x, cy - v * half );
			pts[count - 1 - c] = new Vector2( x, cy + v * half );
		}

		bitmap.SetFill( color );
		bitmap.DrawPolygon( pts );
	}

	/// <summary>
	/// One line through the primary data at <paramref name="fraction"/> of its height from <paramref name="baseY"/>,
	/// drawn segment by segment in the column colours; silent stretches are skipped.
	/// </summary>
	void Strand( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, int cols, float pad, float baseY, float fraction, float direction, float alpha, Color[] colors, float lineWidth )
	{
		var half = height * 0.5f - pad;
		var prevX = X( width, cols, pad, 0 );
		var prevV = waveform.ColumnLevel( 0 );
		for ( var c = 1; c < cols; c++ )
		{
			var x = X( width, cols, pad, c );
			var v = waveform.ColumnLevel( c );
			if ( prevV >= VoiceVisualizerDotLayout.ActiveThreshold || v >= VoiceVisualizerDotLayout.ActiveThreshold )
			{
				var color = alpha >= 1f ? colors[c] : VoiceVisualizerPalette.WithAlpha( colors[c], alpha );
				bitmap.SetPen( color, lineWidth );
				bitmap.DrawLine(
					new Vector2( prevX, baseY + direction * prevV * half * fraction ),
					new Vector2( x, baseY + direction * v * half * fraction ) );
			}

			prevX = x;
			prevV = v;
		}
	}

	/// <summary>A horizontal line at <paramref name="y"/> under the sounding columns only.</summary>
	static void ActiveLine( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, int cols, float pad, float y, Color color, float lineWidth )
	{
		var first = -1;
		var last = -1;
		for ( var c = 0; c < cols; c++ )
		{
			if ( waveform.ColumnLevel( c ) < VoiceVisualizerDotLayout.ActiveThreshold ) continue;
			if ( first < 0 ) first = c;
			last = c;
		}

		if ( first < 0 ) return;
		bitmap.SetPen( color, lineWidth );
		bitmap.DrawLine( new Vector2( X( width, cols, pad, first ), y ), new Vector2( X( width, cols, pad, last ), y ) );
	}

	/// <summary>Loudness history rises above the centre line in teal; the viseme spectrum falls below it in pink.</summary>
	void PaintTide( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, string style, int cols, float pad, float lineWidth )
	{
		var cy = height * 0.5f;
		var half = height * 0.5f - pad;
		AreaFrom( bitmap, width, waveform, cols, pad, SourceBand, cy, half,
			VoiceVisualizerPalette.WithAlpha( VoiceVisualizerStylePalette.Secondary( style, 0.5f ), 0.62f ),
			VoiceVisualizerStylePalette.AccentLow( style ), lineWidth );
		AreaFrom( bitmap, width, waveform, cols, pad, SourceWave, cy, -half,
			VoiceVisualizerPalette.WithAlpha( VoiceVisualizerStylePalette.Primary( style, 0.5f ), 0.55f ),
			VoiceVisualizerStylePalette.Accent( style ), lineWidth );
	}

	/// <summary>Held spectrum behind the live spectrum, both rising from the bottom, with a bright ridge on the held one.</summary>
	void PaintPeaks( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, string style, int cols, float pad, float lineWidth )
	{
		var baseY = height - pad;
		var full = -(height - pad * 2f);
		var back = VoiceVisualizerStylePalette.Secondary( style, 0.5f );
		var front = VoiceVisualizerStylePalette.Primary( style, 0.5f );
		AreaFrom( bitmap, width, waveform, cols, pad, SourcePeak, baseY, full, VoiceVisualizerPalette.WithAlpha( back, 0.9f ), back, 0f );
		AreaFrom( bitmap, width, waveform, cols, pad, SourceLevel, baseY, full * 0.82f, VoiceVisualizerPalette.WithAlpha( front, 0.88f ), front, 0f );
		Ridge( bitmap, width, waveform, cols, pad, SourcePeak, baseY, full, VoiceVisualizerStylePalette.Accent( style ), lineWidth );
	}

	/// <summary>Filled area from <paramref name="baseY"/> by <paramref name="extent"/> times the source, with an optional ridge line.</summary>
	void AreaFrom( Bitmap bitmap, int width, VoiceVisualizerWaveform waveform, int cols, float pad, int source, float baseY, float extent, Color fill, Color stroke, float lineWidth )
	{
		if ( !AnyActive( waveform, cols, source ) ) return;
		var pts = Points( cols + 2 );
		pts[0] = new Vector2( X( width, cols, pad, 0 ), baseY );
		for ( var c = 0; c < cols; c++ )
		{
			pts[c + 1] = new Vector2( X( width, cols, pad, c ), baseY + extent * Value( waveform, source, c ) );
		}

		pts[cols + 1] = new Vector2( X( width, cols, pad, cols - 1 ), baseY );
		bitmap.SetFill( fill );
		bitmap.DrawPolygon( pts );
		if ( lineWidth > 0f ) Ridge( bitmap, width, waveform, cols, pad, source, baseY, extent, stroke, lineWidth );
	}

	void Ridge( Bitmap bitmap, int width, VoiceVisualizerWaveform waveform, int cols, float pad, int source, float baseY, float extent, Color stroke, float lineWidth )
	{
		if ( !AnyActive( waveform, cols, source ) ) return;
		var pts = Points( cols );
		for ( var c = 0; c < cols; c++ )
		{
			pts[c] = new Vector2( X( width, cols, pad, c ), baseY + extent * Value( waveform, source, c ) );
		}

		bitmap.SetPen( stroke, lineWidth );
		bitmap.DrawLines( pts );
	}

	/// <summary>
	/// For each span (a few columns, twice that, three times that), the loudness at each point minus the loudness that
	/// span earlier: positive where the voice was getting louder, negative where it was fading. Each span is a mirrored
	/// pair (cyan one way, pink the other), so the pairs cross the centre wherever the loudness turns and lie flat on it
	/// while the voice holds steady.
	/// </summary>
	void PaintHelix( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, int cols, float pad, Color[] primary, Color[] secondary, float lineWidth )
	{
		var half = height * 0.5f - pad;
		var cy = height * 0.5f;
		var shift = Math.Max( 1, cols / 10 );
		var strandWidth = lineWidth * 0.75f;

		for ( var k = HelixSpans; k >= 1; k-- )
		{
			var delay = k * shift;
			for ( var side = 0; side < 2; side++ )
			{
				var sign = side == 0 ? -1f : 1f;
				var colors = side == 0 ? primary : secondary;
				var prevX = X( width, cols, pad, 0 );
				var prevLevel = waveform.WaveLevel( 0 );
				var prevD = prevLevel - waveform.WaveLevel( delay );

				// The strand ends where the history runs out a span back
				for ( var c = 1; c + delay < cols; c++ )
				{
					var x = X( width, cols, pad, c );
					var level = waveform.WaveLevel( c );
					var d = level - waveform.WaveLevel( c + delay );
					if ( prevLevel >= VoiceVisualizerDotLayout.ActiveThreshold || level >= VoiceVisualizerDotLayout.ActiveThreshold )
					{
						bitmap.SetPen( VoiceVisualizerPalette.WithAlpha( colors[c], 0.9f ), strandWidth );
						bitmap.DrawLine( new Vector2( prevX, cy + sign * prevD * half ), new Vector2( x, cy + sign * d * half ) );
					}

					prevX = x;
					prevLevel = level;
					prevD = d;
				}
			}
		}
	}

	/// <summary>
	/// Nested rings in a blob at most about three times as wide as it is tall. The radius at each angle is the spectrum
	/// band at that angle (low bands at the right edge, high bands at the left, mirrored top and bottom so each ring
	/// closes cleanly), averaged with its neighbouring bands and scaled so the strongest direction reaches the edge at
	/// the loudest band's level; a silent stretch of the spectrum pulls the rings in. On a wide card the blob sits at
	/// the right end, clear of the name.
	/// </summary>
	void PaintContour( Bitmap bitmap, int width, int height, VoiceVisualizerWaveform waveform, string style, float pad, float lineWidth )
	{
		var peak = waveform.PeakLevel;
		if ( peak < VoiceVisualizerDotLayout.ActiveThreshold ) return;

		var pts = Points( ContourPoints );
		var ry = height * 0.5f - pad - lineWidth;
		var rx = MathF.Min( width * 0.5f - pad - lineWidth, ry * 3.2f );
		var cx = MathF.Max( width * 0.5f, width - pad - lineWidth - rx );
		var cy = height * 0.5f;
		var ringWidth = lineWidth * 0.8f;

		var strongest = 0f;
		for ( var i = 0; i < ContourPoints; i++ )
		{
			var angle = i / (float)ContourPoints * MathF.PI * 2f;
			var u = 1f - MathF.Abs( angle / MathF.PI - 1f );
			var shape = (waveform.BandAt( u - 0.16f ) + waveform.BandAt( u - 0.08f ) * 2f + waveform.BandAt( u ) * 3f
				+ waveform.BandAt( u + 0.08f ) * 2f + waveform.BandAt( u + 0.16f )) / 9f;
			_contourShape[i] = shape;
			if ( shape > strongest ) strongest = shape;
		}

		if ( strongest <= 0.0001f ) return;
		var fit = peak / strongest;
		for ( var i = 0; i < ContourPoints; i++ ) _contourShape[i] *= fit;

		for ( var k = 0; k < ContourRings; k++ )
		{
			var ringScale = 1f - k / (float)ContourRings * 0.84f;
			for ( var i = 0; i < ContourPoints; i++ )
			{
				var angle = i / (float)ContourPoints * MathF.PI * 2f;
				var r = ringScale * _contourShape[i];
				pts[i] = new Vector2( cx + MathF.Cos( angle ) * rx * r, cy + MathF.Sin( angle ) * ry * r );
			}

			bitmap.SetPen( VoiceVisualizerStylePalette.Layer( style, k, ContourRings ), ringWidth );
			bitmap.DrawPolygon( pts );
		}
	}

	static float Value( VoiceVisualizerWaveform waveform, int source, int column )
	{
		if ( source == SourcePeak ) return MathF.Max( waveform.ColumnLevel( column ), waveform.ColumnPeak( column ) );
		if ( source == SourceWave ) return waveform.WaveLevel( column );
		if ( source == SourceBand ) return waveform.BandLevel( column );
		return waveform.ColumnLevel( column );
	}

	static bool AnyActive( VoiceVisualizerWaveform waveform, int cols, int source )
	{
		for ( var c = 0; c < cols; c++ )
		{
			if ( Value( waveform, source, c ) >= VoiceVisualizerDotLayout.ActiveThreshold ) return true;
		}

		return false;
	}

	static float X( int width, int cols, float pad, int column )
	{
		return pad + (width - pad * 2f) * column / (cols - 1);
	}

	Vector2[] Points( int count )
	{
		if ( _points.ContainsKey( count ) ) return _points[count];
		var created = new Vector2[count];
		_points[count] = created;
		return created;
	}
}
