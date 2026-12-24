/// <summary>
/// How many columns a style draws on a canvas and how wide each is. Dot and bar styles get a whole number of pixels per
/// column, so every dot and gap is the same size; curves get a point every few pixels. Engine-free.
/// </summary>
public static class VoiceVisualizerGrid
{
	/// <summary>Canvas pixels per column for a dot or bar style, 0 for a curve.</summary>
	public static int Pitch( string style, int width, int height, int columns, int rows, float pixel )
	{
		if ( VoiceVisualizerStyles.IsHalftone( style ) ) return Math.Max( 3, (int)MathF.Round( height / (float)Math.Max( 6, rows ) ) );
		if ( style == VoiceVisualizerStyles.Dots ) return Math.Max( 3, (int)MathF.Round( 4f * pixel ) );
		if ( style == VoiceVisualizerStyles.Scroll ) return Math.Max( 3, (int)MathF.Round( 3f * pixel ) );
		if ( !VoiceVisualizerStyles.IsBars( style ) ) return 0;
		// The setting counts the columns of an inline card
		var wanted = VoiceVisualizerCardSize.InlineWellWidth * pixel / Math.Max( 1, columns );
		return Math.Max( 3, (int)MathF.Round( wanted ) );
	}

	/// <summary>The columns that fit, never more than the waveform holds.</summary>
	public static int Columns( int width, int pitch, float pixel )
	{
		var count = pitch > 0 ? width / pitch : (int)(width / (2.6f * pixel));
		return Math.Clamp( count, 12, VoiceVisualizerWaveform.MaxColumns );
	}

	/// <summary>Rows of dots in a halftone column: odd, so there is one on the centre line.</summary>
	public static int DotRows( int height, int pitch )
	{
		var rows = Math.Max( 3, height / pitch );
		return rows % 2 == 0 ? rows - 1 : rows;
	}

	/// <summary>Where the first column starts so the grid sits centred.</summary>
	public static int Left( int width, int columns, int pitch ) => (width - columns * pitch) / 2;
}
