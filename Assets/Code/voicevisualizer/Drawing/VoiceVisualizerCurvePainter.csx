/// <summary>
/// The styles made of curves, every point placed by the live voice:
/// <list type="bullet">
/// <item><c>ribbon</c>: a violet to blue ribbon inside a taller crimson wave of its peaks.</item>
/// <item><c>bloom</c>: the crimson wave hollow, with a violet lens floating in it.</item>
/// <item><c>strings</c>, <c>lens</c>, <c>hills</c>: bundles of fine lines at fractions of the voice.</item>
/// <item><c>tide</c>: loudness above the centre line, the lipsync bands below it.</item>
/// <item><c>peaks</c>, <c>skyline</c>: two mountain ranges fading downwards, the peaks behind the live voice.</item>
/// <item><c>helix</c>: how the voice swings around its own average, repeated from cyan to pink.</item>
/// <item><c>contour</c>: nested rings pushed outwards by the bands around them.</item>
/// <item><c>scope</c>: the same swing as one glowing line, held still at both ends.</item>
/// <item><c>phase</c>: two waves whose height is the loudness and which move by how much is said; only the wave shape
/// itself is drawn.</item>
/// </list>
/// </summary>
public sealed class VoiceVisualizerCurvePainter
{
	const int HelixStrands = 6;
	const int HelixShift = 1;
	const int RingPoints = 28;
	const int LinePoints = 56;
	const float PhaseCycles = 3.5f;

	// One array for each kind of shape, as a style may draw several kinds of different length in one picture
	Vector2[] _lens = new Vector2[0];
	Vector2[] _strands = new Vector2[0];
	Vector2[] _area = new Vector2[0];
	Vector2[] _path = new Vector2[0];
	Vector2[] _rings = new Vector2[0];
	Vector2[] _line = new Vector2[LinePoints];
	Vector2[] _second = new Vector2[LinePoints];
	float[] _heights = new float[256];
	float[] _ringCos;
	float[] _ringSin;

	public void Ribbon( VoiceVisualizerFrame frame )
	{
		var voice = frame.Voice;
		frame.FillAcross( true );
		Lens( frame, frame.Peaks ? voice.Crests : voice.Levels, 0f, 1f );
		frame.FillAcross( false );
		Lens( frame, voice.Levels, 0f, 0.6f );
	}

	public void Bloom( VoiceVisualizerFrame frame )
	{
		var voice = frame.Voice;
		frame.FillAcross( true );
		Lens( frame, frame.Peaks ? voice.Crests : voice.Levels, 0.56f, 1f );
		frame.FillAcross( false );
		Lens( frame, voice.Levels, 0.07f, 0.4f );
	}

	public void Strings( VoiceVisualizerFrame frame )
	{
		var middle = frame.Height * 0.5f;
		frame.FillAcross( true );
		Strands( frame, middle, middle * 0.8f, -1f, 1.15f );
		frame.FillAcross( false );
		Strands( frame, middle, middle, 1f, 1.15f );
	}

	public void LineLens( VoiceVisualizerFrame frame )
	{
		var middle = frame.Height * 0.5f;
		frame.FillAcross( false );
		Strands( frame, middle, middle, 1f, 1.15f );
		Strands( frame, middle, middle, -1f, 1.15f );
	}

	public void Hills( VoiceVisualizerFrame frame )
	{
		var bottom = frame.Height - frame.Pixel;
		frame.Bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( frame.Ink.Second[0], 0.4f ) );
		Area( frame, frame.Voice.Levels, bottom, bottom, 1f, 1 );
		frame.FillAcross( false );
		Strands( frame, bottom, bottom, 1f, 1.5f );
		if ( frame.Voice.PeakLevel < VoiceVisualizerWaveform.Visible ) return;
		frame.Bitmap.DrawRect( new Rect( 0f, bottom - 0.5f * frame.Pixel, frame.Width, 1.5f * frame.Pixel ) );
	}

	public void Tide( VoiceVisualizerFrame frame )
	{
		var middle = frame.Height * 0.5f;
		var room = middle - frame.Pixel;
		FillFading( frame, frame.Ink.Second[0], 0.95f, 0.5f, middle, frame.Height );
		var drawn = Area( frame, frame.Voice.Bands, middle, room, -1f, 1 );
		Edge( frame, drawn, frame.Ink.Second[0] );
		FillFading( frame, frame.Ink.Main[0], 0.9f, 0.3f, 0f, middle );
		drawn = Area( frame, frame.Voice.Wave, middle, room, 1f, 1 );
		Edge( frame, drawn, frame.Ink.Line );
	}

	/// <summary><paramref name="second"/>: the front range in the second colour (<c>skyline</c>) or the same one.</summary>
	public void Peaks( VoiceVisualizerFrame frame, bool second )
	{
		var bottom = (float)frame.Height;
		var room = bottom - 1.5f * frame.Pixel;
		var back = frame.Ink.Main[0];
		FillFading( frame, back, 0.62f, 0.12f, 0f, bottom );
		var drawn = Area( frame, frame.Voice.Crests, bottom, room, 1f, 2 );
		Edge( frame, drawn, back );
		var front = second ? frame.Ink.Second[0] : back;
		FillFading( frame, front, 1f, 0.45f, bottom * 0.35f, bottom );
		drawn = Area( frame, frame.Voice.Levels, bottom, room * 0.66f, 1f, 2 );
		Edge( frame, drawn, frame.Ink.Line );
	}

	public void Helix( VoiceVisualizerFrame frame )
	{
		if ( frame.Voice.PeakLevel < VoiceVisualizerWaveform.Visible ) return;
		var points = Math.Clamp( (int)(frame.Width / (4f * frame.Pixel)), 20, 40 );
		var total = points + HelixStrands * HelixShift;
		var middle = frame.Height * 0.5f;
		var room = middle - frame.Pixel;
		for ( var i = 0; i < total; i++ )
		{
			_heights[i] = middle - frame.Voice.SwingAt( i * VoiceVisualizerWaveform.WindowSeconds / total ) * room;
		}

		var path = Fit( ref _path, points );
		var spacing = frame.Width / (float)(points - 1);
		for ( var s = HelixStrands - 1; s >= 0; s-- )
		{
			// The same wave, a little older in every strand
			var from = s * HelixShift;
			for ( var i = 0; i < points; i++ ) path[i] = new Vector2( i * spacing, _heights[from + i] );
			frame.Bitmap.SetPen( VoiceVisualizerPalette.Ramp( frame.Ink.MainStops, s / (float)(HelixStrands - 1) ), 1.15f * frame.Pixel );
			frame.Bitmap.DrawLines( path );
		}
	}

	public void Contour( VoiceVisualizerFrame frame )
	{
		var voice = frame.Voice;
		if ( voice.PeakLevel < VoiceVisualizerWaveform.Visible ) return;
		if ( _ringCos is null )
		{
			_ringCos = new float[RingPoints + 1];
			_ringSin = new float[RingPoints + 1];
			for ( var i = 0; i <= RingPoints; i++ )
			{
				_ringCos[i] = MathF.Cos( i * MathF.PI * 2f / RingPoints );
				_ringSin[i] = MathF.Sin( i * MathF.PI * 2f / RingPoints );
			}
		}

		// The outline: the bands run up and down twice on the way around, which gives the shape its lobes, over a round
		// middle that grows with the loudness
		var bands = voice.Levels;
		var last = frame.Columns - 1;
		var middle = frame.Height * 0.5f;
		var size = middle * MathF.Min( 1f, voice.PeakLevel * 2.5f );
		var round = 0.36f + 0.24f * voice.Loudness;
		for ( var i = 0; i < RingPoints; i++ )
		{
			var turn = (i * 4f / RingPoints + 0.35f) % 2f;
			_heights[RingPoints + 1 + i] = bands[(int)((turn <= 1f ? turn : 2f - turn) * last)];
		}

		for ( var i = 0; i <= RingPoints; i++ )
		{
			// Softened over its neighbours, so the lobes are round
			var at = RingPoints + 1;
			var band = 0.36f * _heights[at + i % RingPoints]
				+ 0.22f * (_heights[at + (i + 1) % RingPoints] + _heights[at + (i + RingPoints - 1) % RingPoints])
				+ 0.1f * (_heights[at + (i + 2) % RingPoints] + _heights[at + (i + RingPoints - 2) % RingPoints]);
			_heights[i] = size * MathF.Min( 0.98f, round + 0.7f * band );
		}

		var rings = Math.Clamp( (int)(middle / (3.6f * frame.Pixel)), 3, 5 );
		var line = 1.1f * frame.Pixel;
		var x = frame.Width * (frame.BesideName ? 0.73f : 0.5f);
		// All rings as one shape: around each outer edge and back along its inner one
		var turnPoints = (RingPoints + 1) * 2;
		var points = Fit( ref _rings, turnPoints * rings );
		for ( var r = 1; r <= rings; r++ )
		{
			var share = r / (float)rings;
			var start = turnPoints * (r - 1);
			var end = start + turnPoints - 1;
			for ( var i = 0; i <= RingPoints; i++ )
			{
				var outer = _heights[i] * share;
				var inner = MathF.Max( 0f, outer - line );
				var across = _ringCos[i] * 1.35f;
				var up = _ringSin[i];
				points[start + i] = new Vector2( x + across * outer, middle - up * outer );
				points[end - i] = new Vector2( x + across * inner, middle - up * inner );
			}
		}

		frame.FillDown( 0f, frame.Height );
		frame.Bitmap.DrawPolygon( points );
	}

	public void Scope( VoiceVisualizerFrame frame )
	{
		if ( frame.Voice.PeakLevel < VoiceVisualizerWaveform.Visible ) return;
		var middle = frame.Height * 0.5f;
		var room = middle - 1.5f * frame.Pixel;
		var span = frame.Width - frame.Left;
		for ( var i = 0; i < LinePoints; i++ )
		{
			var t = i / (float)(LinePoints - 1);
			var hold = MathF.Max( 0f, MathF.Sin( t * MathF.PI ) );
			var swing = frame.Voice.SwingAt( (1f - t) * 0.8f );
			_line[i] = new Vector2( frame.Left + span * t, middle - swing * MathF.Sqrt( hold ) * room );
		}

		frame.Bitmap.SetPen( VoiceVisualizerPalette.WithAlpha( frame.Ink.Main[0], 0.4f ), 4.5f * frame.Pixel );
		frame.Bitmap.DrawLines( _line );
		frame.Bitmap.SetPen( frame.Ink.Line, 1.75f * frame.Pixel );
		frame.Bitmap.DrawLines( _line );
	}

	public void Phase( VoiceVisualizerFrame frame )
	{
		if ( frame.Voice.PeakLevel < VoiceVisualizerWaveform.Visible ) return;
		var middle = frame.Height * 0.5f;
		var room = middle - 1.5f * frame.Pixel;
		var span = frame.Width - frame.Left;
		var wave = frame.Voice.Wave;
		var last = frame.Columns - 1;
		// 10000 units, where the travel starts over, are a whole number of turns
		var moved = frame.Voice.Travel * MathF.PI * 6f;
		for ( var i = 0; i < LinePoints; i++ )
		{
			var t = i / (float)(LinePoints - 1);
			var angle = t * PhaseCycles * MathF.PI * 2f - moved;
			var tall = wave[(int)(t * last)] * room;
			var x = frame.Left + span * t;
			_line[i] = new Vector2( x, middle - MathF.Sin( angle ) * tall );
			_second[i] = new Vector2( x, middle + MathF.Cos( angle ) * tall );
		}

		frame.Bitmap.SetPen( VoiceVisualizerPalette.WithAlpha( frame.Ink.Second[0], 0.5f ), 1.5f * frame.Pixel );
		frame.Bitmap.DrawLines( _second );
		frame.Bitmap.SetPen( frame.Ink.Main[0], 2f * frame.Pixel );
		frame.Bitmap.DrawLines( _line );
	}

	// ---- Shapes

	static Vector2[] Fit( ref Vector2[] points, int count )
	{
		if ( points.Length != count ) points = new Vector2[count];
		return points;
	}

	// The voice mirrored around the centre line, from `inner` to `outer` of its height
	void Lens( VoiceVisualizerFrame frame, float[] values, float inner, float outer )
	{
		var columns = frame.Columns;
		var points = Fit( ref _lens, columns * 2 );
		var middle = frame.Height * 0.5f;
		var room = middle - 0.5f * frame.Pixel;
		var spacing = frame.Width / (float)(columns - 1);
		var end = points.Length - 1;
		if ( inner <= 0f )
		{
			for ( var c = 0; c < columns; c++ )
			{
				var tall = values[c] * outer * room;
				points[c] = new Vector2( c * spacing, middle - tall );
				points[end - c] = new Vector2( c * spacing, middle + tall );
			}

			frame.Bitmap.DrawPolygon( points );
			return;
		}

		for ( var side = -1; side <= 1; side += 2 )
		{
			for ( var c = 0; c < columns; c++ )
			{
				var tall = values[c] * room * side;
				points[c] = new Vector2( c * spacing, middle + tall * outer );
				points[end - c] = new Vector2( c * spacing, middle + tall * inner );
			}

			frame.Bitmap.DrawPolygon( points );
		}
	}

	// Fine lines at equal fractions of the voice, from `baseline` up (direction 1) or down (-1), as one shape: along each
	// line's upper edge and back along its lower one
	void Strands( VoiceVisualizerFrame frame, float baseline, float room, float direction, float width )
	{
		var columns = frame.Columns;
		var levels = frame.Voice.Levels;
		var strands = Math.Clamp( (int)(room / ((width + 2.5f) * frame.Pixel)), 3, 6 );
		var points = Fit( ref _strands, columns * 2 * strands );
		var spacing = frame.Width / (float)(columns - 1);
		var line = width * frame.Pixel;
		var at = 0;
		for ( var s = strands; s >= 1; s-- )
		{
			var size = room * s / strands * direction;
			var thick = line * direction;
			for ( var c = 0; c < columns; c++ ) points[at++] = new Vector2( c * spacing, baseline - levels[c] * size );
			for ( var c = columns - 1; c >= 0; c-- )
			{
				var tall = levels[c] * size;
				points[at++] = new Vector2( c * spacing, baseline - (direction > 0f ? MathF.Max( 0f, tall - thick ) : MathF.Min( 0f, tall - thick )) );
			}
		}

		frame.Bitmap.DrawPolygon( points );
	}

	// The voice as a filled area on `baseline`. Returns the points of its edge, for Edge
	Vector2[] Area( VoiceVisualizerFrame frame, float[] values, float baseline, float room, float direction, int every )
	{
		var count = (frame.Columns + every - 1) / every;
		var points = Fit( ref _path, count );
		var loop = Fit( ref _area, count + 2 );
		var spacing = frame.Width / (float)(count - 1);
		for ( var i = 0; i < count; i++ )
		{
			points[i] = new Vector2( i * spacing, baseline - values[i * every] * room * direction );
			loop[i] = points[i];
		}

		loop[count] = new Vector2( frame.Width, baseline );
		loop[count + 1] = new Vector2( 0f, baseline );
		frame.Bitmap.DrawPolygon( loop );
		return points;
	}

	static void Edge( VoiceVisualizerFrame frame, Vector2[] points, Color color )
	{
		if ( frame.Voice.PeakLevel < VoiceVisualizerWaveform.Visible ) return;
		frame.Bitmap.SetPen( color, 1.4f * frame.Pixel );
		frame.Bitmap.DrawLines( points );
	}

	// One colour fading from `from` to `to` opacity down the canvas
	static void FillFading( VoiceVisualizerFrame frame, Color color, float from, float to, float top, float bottom )
	{
		frame.Bitmap.SetLinearGradient( new Vector2( 0f, top ), new Vector2( 0f, bottom ),
			new Gradient( new Gradient.ColorFrame( 0f, VoiceVisualizerPalette.WithAlpha( color, from ) ), new Gradient.ColorFrame( 1f, VoiceVisualizerPalette.WithAlpha( color, to ) ) ) );
	}
}
