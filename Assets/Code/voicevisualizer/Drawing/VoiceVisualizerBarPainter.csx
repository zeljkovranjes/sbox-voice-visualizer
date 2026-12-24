/// <summary>
/// The styles with one upright shape per column. Every shape is one piece: what shows the recent peak always grows out
/// of the bar it belongs to.
/// <list type="bullet">
/// <item><c>bars</c>: solid bars standing on the bottom edge.</item>
/// <item><c>led</c>: a solid mirrored core with segments stacked on it up to the peak.</item>
/// <item><c>glow</c>: mirrored bars, with soft teal spikes behind the loudest ones.</item>
/// <item><c>needles</c>: spikes, a bright one in front of a deeper, taller one.</item>
/// <item><c>scroll</c>: thin mirrored bars, the newest at the right edge, fading out before the name.</item>
/// <item><c>vu</c>: a row of dashes lit left to right by the loudness, the last ones up to the peak dimmer.</item>
/// </list>
/// </summary>
public sealed class VoiceVisualizerBarPainter
{
	const int Dashes = 16;

	Vector2[] _diamond = new Vector2[4];

	public void Bars( VoiceVisualizerFrame frame )
	{
		var bitmap = frame.Bitmap;
		var levels = frame.Voice.Levels;
		var colors = frame.Ink.Main;
		var pitch = frame.Pitch;
		var width = pitch - frame.Px( 1f );
		var bottom = frame.Height;
		var room = frame.Height - frame.Pixel;
		var x = VoiceVisualizerGrid.Left( frame.Width, frame.Columns, pitch );
		for ( var c = 0; c < frame.Columns; c++, x += pitch )
		{
			var level = levels[c];
			var tall = level * room;
			if ( tall < 1f ) continue;
			frame.FillColumn( colors[c], level );
			bitmap.DrawRect( new Rect( x, bottom - tall, width, tall ) );
		}
	}

	public void Led( VoiceVisualizerFrame frame )
	{
		var bitmap = frame.Bitmap;
		var levels = frame.Voice.Levels;
		var crests = frame.Voice.Crests;
		var columns = frame.Columns;
		var pitch = frame.Pitch;
		var gap = frame.Px( 1f );
		var width = pitch - gap;
		var segment = frame.Px( 2f );
		var middle = frame.Height / 2;
		var left = VoiceVisualizerGrid.Left( frame.Width, columns, pitch );
		// Everything sits on whole pixels, so plain edges are as sharp and cost a quarter
		bitmap.SetAntialias( false );
		var x = left;
		var first = -1;
		var last = 0;
		for ( var c = 0; c < columns; c++, x += pitch )
		{
			var crest = crests[c];
			if ( crest < VoiceVisualizerWaveform.Visible ) continue;
			if ( first < 0 ) first = x;
			last = x + width;
			var level = levels[c];
			var core = Math.Max( 1, (int)(level * 0.8f * middle) );
			frame.FillColumn( frame.Ink.Main[c], level );
			bitmap.DrawRect( new Rect( x, middle - core, width, core * 2 ) );

			// The segments start right on the core: two at least, more up to the peak
			var top = (int)((frame.Peaks ? crest : level) * middle);
			var at = core + gap;
			if ( at + segment > middle || core < segment ) continue;
			bitmap.SetFill( frame.Ink.Second[c] );
			do
			{
				bitmap.DrawRect( new Rect( x, middle - at - segment, width, segment ) );
				bitmap.DrawRect( new Rect( x, middle + at, width, segment ) );
				at += segment + gap;
			}
			while ( at + segment <= top );
		}

		if ( first >= 0 )
		{
			bitmap.SetFill( frame.Ink.Line );
			bitmap.DrawRect( new Rect( first, middle, last - first, frame.Px( 1f ) ) );
		}

		bitmap.SetAntialias( true );
	}

	public void Glow( VoiceVisualizerFrame frame )
	{
		var bitmap = frame.Bitmap;
		var levels = frame.Voice.Levels;
		var crests = frame.Voice.Crests;
		var columns = frame.Columns;
		var pitch = frame.Pitch;
		var width = pitch - frame.Px( 1f );
		var middle = frame.Height * 0.5f;
		var left = VoiceVisualizerGrid.Left( frame.Width, columns, pitch );

		// A tall soft spike behind each local peak
		if ( frame.Peaks )
		{
			var spike = VoiceVisualizerPalette.WithAlpha( frame.Ink.Line, 0.42f );
			for ( var c = 1; c < columns - 1; c++ )
			{
				var crest = crests[c];
				if ( crest < 0.16f || crest < crests[c - 1] || crest <= crests[c + 1] ) continue;
				bitmap.SetFill( spike );
				Diamond( bitmap, left + (c + 0.5f) * pitch, middle, pitch * 1.9f, MathF.Min( 1f, crest * 1.3f ) * middle, MathF.Min( 1f, crest * 1.3f ) * middle );
			}
		}

		var x = left;
		var first = -1;
		for ( var c = 0; c < columns; c++, x += pitch )
		{
			var tall = levels[c] * 0.82f * middle;
			if ( tall < 0.5f ) continue;
			if ( first < 0 ) first = x;
			frame.FillColumn( frame.Ink.Main[c], levels[c] );
			bitmap.DrawRect( new Rect( x, middle - tall, width, tall * 2f ) );
		}

		if ( first < 0 ) return;
		bitmap.SetFill( frame.Ink.Line );
		bitmap.DrawRect( new Rect( first, middle - 0.5f * frame.Pixel, left + columns * pitch - first, frame.Pixel ) );
	}

	public void Needles( VoiceVisualizerFrame frame )
	{
		var bitmap = frame.Bitmap;
		var levels = frame.Voice.Levels;
		var crests = frame.Voice.Crests;
		var pitch = frame.Pitch;
		// Widest low down, a long point upwards and a short one below
		var waist = frame.Height * 0.72f;
		var below = frame.Height - waist;
		var x = VoiceVisualizerGrid.Left( frame.Width, frame.Columns, pitch ) + pitch * 0.5f;
		for ( var c = 0; c < frame.Columns; c++, x += pitch )
		{
			var crest = frame.Peaks ? crests[c] : levels[c];
			if ( crest < VoiceVisualizerWaveform.Visible ) continue;
			bitmap.SetFill( frame.Ink.Second[c] );
			Diamond( bitmap, x, waist, pitch * 0.5f, crest * waist, crest * below );
			var level = levels[c] * 0.82f;
			if ( level * waist < 2f ) continue;
			frame.FillColumn( frame.Ink.Main[c], level );
			Diamond( bitmap, x, waist, pitch * 0.36f, level * waist, level * below );
		}
	}

	public void Scroll( VoiceVisualizerFrame frame )
	{
		var bitmap = frame.Bitmap;
		var levels = frame.Voice.Levels;
		var columns = frame.Columns;
		var pitch = frame.Pitch;
		var width = pitch - frame.Px( 1f );
		var middle = frame.Height * 0.5f;
		var room = middle - frame.Pixel;
		var fading = Math.Max( 1f, columns * 0.3f );
		var x = frame.Width - pitch;
		for ( var c = 0; c < columns; c++, x -= pitch )
		{
			var level = levels[c];
			if ( level < VoiceVisualizerWaveform.Visible ) continue;
			var tall = MathF.Max( frame.Pixel, level * room );
			bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( frame.Ink.Main[c], MathF.Min( 1f, (columns - c) / fading ) ) );
			bitmap.DrawRect( new Rect( x, middle - tall, width, tall * 2f ) );
		}
	}

	public void Vu( VoiceVisualizerFrame frame )
	{
		var bitmap = frame.Bitmap;
		var lit = frame.Voice.Loudness * Dashes;
		var top = frame.Peaks ? frame.Voice.LoudnessCrest * Dashes : lit;
		var pitch = (frame.Width - frame.Left) / (float)Dashes;
		var width = frame.Px( 2.5f );
		var tall = MathF.Min( frame.Px( 14f ), frame.Height * 0.8f );
		var y = (frame.Height - tall) * 0.5f;
		for ( var i = 0; i < Dashes; i++ )
		{
			var u = i / (float)(Dashes - 1);
			var color = VoiceVisualizerPalette.Ramp( frame.Ink.MainStops, u );
			// Lit, then half lit up to the peak, then a hint of the scale
			var share = Math.Clamp( lit - i, 0f, 1f );
			var held = Math.Clamp( top - i, 0f, 1f );
			// The loudest dashes run towards white
			if ( u > 0.7f ) color = VoiceVisualizerPalette.Brighten( color, (u - 0.7f) * 2f * share );
			bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( color, 0.14f + 0.4f * held + 0.46f * share ) );
			bitmap.DrawRect( new Rect( (int)(frame.Left + pitch * i + (pitch - width) * 0.5f), y, width, tall ) );
		}
	}

	void Diamond( Bitmap bitmap, float x, float y, float half, float up, float down )
	{
		_diamond[0] = new Vector2( x, y - up );
		_diamond[1] = new Vector2( x + half, y );
		_diamond[2] = new Vector2( x, y + down );
		_diamond[3] = new Vector2( x - half, y );
		bitmap.DrawPolygon( _diamond );
	}
}
