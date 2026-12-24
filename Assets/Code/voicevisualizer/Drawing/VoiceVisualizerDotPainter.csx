/// <summary>
/// The dotted styles. <c>halftone</c> and <c>ember</c>: columns of dots growing from the centre line, small at their
/// tips; the recent peak continues the same column in small dots, so nothing floats apart from it. <c>dots</c>: rows of
/// dots lifted by the voice, the top row the most, over two rows in the colours of the rainbow.
/// </summary>
public static class VoiceVisualizerDotPainter
{
	const int WaveRows = 6;

	public static void Halftone( VoiceVisualizerFrame frame )
	{
		var bitmap = frame.Bitmap;
		var levels = frame.Voice.Levels;
		var crests = frame.Voice.Crests;
		var colors = frame.Ink.Main;
		var columns = frame.Columns;
		var pitch = frame.Pitch;
		var rows = VoiceVisualizerGrid.DotRows( frame.Height, pitch );
		var half = (rows - 1) / 2;
		// Centred on a pixel, so small dots come out round
		var center = (pitch - 1) / 2 + 0.5f;
		var middle = (frame.Height - rows * pitch) / 2 + half * pitch + center;
		var full = pitch * 0.39f;
		var tip = pitch * 0.24f;
		var x = VoiceVisualizerGrid.Left( frame.Width, columns, pitch ) + center;

		for ( var c = 0; c < columns; c++, x += pitch )
		{
			var crest = crests[c];
			if ( crest < VoiceVisualizerWaveform.Visible ) continue;
			var level = levels[c];
			frame.FillColumn( colors[c], level );
			var reach = level * (half + 1);
			var end = frame.Peaks ? crest * (half + 1) - 0.4f : 0f;
			bitmap.DrawCircle( x, middle, reach >= 1f ? full : tip + (full - tip) * reach );
			for ( var r = 1; r <= half; r++ )
			{
				var inside = reach - r;
				if ( inside <= 0f && r > end ) break;
				var radius = inside >= 1f ? full : inside > 0f ? tip + (full - tip) * inside : tip;
				bitmap.DrawCircle( x, middle - r * pitch, radius );
				bitmap.DrawCircle( x, middle + r * pitch, radius );
			}
		}
	}

	public static void Waves( VoiceVisualizerFrame frame )
	{
		var bitmap = frame.Bitmap;
		var levels = frame.Voice.Levels;
		var crests = frame.Voice.Crests;
		var columns = frame.Columns;
		var pitch = frame.Pitch;
		var height = frame.Height;
		var radius = 1.15f * frame.Pixel;
		var left = VoiceVisualizerGrid.Left( frame.Width, columns, pitch ) + (pitch - 1) / 2 + 0.5f;

		for ( var r = 0; r < WaveRows; r++ )
		{
			var down = r / (float)(WaveRows - 1);
			var rest = height * (0.44f + 0.5f * down);
			var lift = height * 0.4f * (1f - down) * (1f - down * 0.35f) + height * 0.05f;
			var rainbow = r >= WaveRows - 2;
			if ( !rainbow ) bitmap.SetFill( VoiceVisualizerPalette.Ramp( frame.Ink.MainStops, r / (float)(WaveRows - 3) ) );
			var x = left;
			for ( var c = 0; c < columns; c++, x += pitch )
			{
				if ( crests[c] < VoiceVisualizerWaveform.Visible ) continue;
				if ( rainbow ) bitmap.SetFill( frame.Ink.Second[c] );
				bitmap.DrawCircle( x, MathF.Max( radius, rest - levels[c] * lift ), radius );
			}
		}
	}
}
