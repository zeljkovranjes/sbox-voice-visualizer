/// <summary>
/// Geometry math for the symmetrical halftone dot-matrix waveform (Style 1, Row 4 Col 2): orthogonal dot grid mirrored
/// around the horizontal centerline, with full interior dots, tapered outer tip dots, and trailing peak-hold pin-dots.
/// </summary>
public static class VoiceVisualizerDotLayout
{
	// Matches the reference ratio: ~5.5px full dot inside ~7.0px pitch (~0.39 radius of pitch)
	public const float FullRadiusRatio = 0.39f;
	public const float MinTipScale = 0.26f;
	public const float TaperSpanRows = 1.35f;
	public const float ActiveThreshold = 0.012f;

	/// <summary>
	/// Returns the column count to render inside <paramref name="width"/>x<paramref name="height"/>.
	/// When <paramref name="fillWidth"/> is true (full-width stacked card), expands columns up to
	/// <see cref="VoiceVisualizerConfig.MaxColumns"/> so the circular grid fills the entire width cleanly.
	/// </summary>
	public static int EffectiveColumns( int width, int height, int requestedColumns, int halfRows, float padding, bool fillWidth )
	{
		var clamped = VoiceVisualizerConfig.ClampColumns( requestedColumns );
		if ( !fillWidth || halfRows <= 0 ) return clamped;
		var usableW = width - padding * 2f;
		var usableH = height - padding * 2f;
		if ( usableW <= 1f || usableH <= 1f ) return clamped;
		var pitchY = usableH / (halfRows * 2f);
		if ( pitchY <= 0.5f ) return clamped;
		var fitted = (int)MathF.Floor( usableW / pitchY );
		if ( fitted <= clamped ) return clamped;
		return VoiceVisualizerConfig.ClampColumns( fitted );
	}

	/// <summary>Grid cell pitch in pixels that fits <paramref name="columns"/> x <c>2*halfRows</c> inside the canvas.</summary>
	public static float ComputePitch( int width, int height, int columns, int halfRows, float padding )
	{
		if ( columns <= 0 || halfRows <= 0 ) return 0f;
		var usableW = width - padding * 2f;
		var usableH = height - padding * 2f;
		if ( usableW <= 1f || usableH <= 1f ) return 0f;

		var pitchX = usableW / columns;
		var pitchY = usableH / (halfRows * 2f);
		return pitchX < pitchY ? pitchX : pitchY;
	}

	/// <summary>Horizontal center X of column <paramref name="column"/> inside a centered grid.</summary>
	public static float ColumnCenterX( int width, int columns, float pitch, int column )
	{
		var gridWidth = columns * pitch;
		var originX = (width - gridWidth) * 0.5f;
		return originX + (column + 0.5f) * pitch;
	}

	/// <summary>
	/// Vertical center Y of dot row <paramref name="rowFromCenter"/> (<c>0</c> = closest to centerline).
	/// Pass <paramref name="upper"/> true for the top mirror half, false for the bottom mirror half.
	/// </summary>
	public static float RowCenterY( int height, float pitch, int rowFromCenter, bool upper )
	{
		var centerY = height * 0.5f;
		var offset = (rowFromCenter + 0.5f) * pitch;
		return upper ? centerY - offset : centerY + offset;
	}

	/// <summary>
	/// Computes the halftone circle radius for a dot at distance <paramref name="rowFromCenter"/> from the centerline
	/// given normalized column level <paramref name="level"/> in [0, 1]. Returns 0 when the dot is outside the envelope.
	/// </summary>
	public static float DotRadius( float level, int rowFromCenter, int halfRows, float pitch )
	{
		if ( pitch <= 0f || halfRows <= 0 || rowFromCenter < 0 || rowFromCenter >= halfRows ) return 0f;
		if ( level < ActiveThreshold || float.IsNaN( level ) ) return 0f;
		if ( level > 1f ) level = 1f;

		// Reach in dot rows from the centerline; soft active speech always lights at least the inner pair
		var reach = 0.35f + level * (halfRows - 0.35f);
		var delta = reach - rowFromCenter;
		if ( delta <= 0f ) return 0f;

		var maxRadius = pitch * FullRadiusRatio;
		if ( delta >= TaperSpanRows ) return maxRadius;

		var t = delta / TaperSpanRows;
		// Smooth ease-out curve so edge dots step cleanly from full -> medium -> tiny pin-dot
		var scale = MinTipScale + (1f - MinTipScale) * MathF.Sqrt( t );
		return maxRadius * scale;
	}

	/// <summary>Row index (0..halfRows-1) for a column's trailing peak-hold pin-dot, or -1 if below active threshold.</summary>
	public static int PeakRowIndex( float peakLevel, int halfRows )
	{
		if ( halfRows <= 0 || peakLevel < ActiveThreshold || float.IsNaN( peakLevel ) ) return -1;
		if ( peakLevel > 1f ) peakLevel = 1f;
		var reach = 0.35f + peakLevel * (halfRows - 0.35f);
		var idx = (int)MathF.Floor( reach );
		if ( idx < 0 ) idx = 0;
		if ( idx >= halfRows ) idx = halfRows - 1;
		return idx;
	}

	/// <summary>Trailing peak-hold pin-dot radius.</summary>
	public static float PeakDotRadius( float pitch ) => pitch * 0.21f;

	/// <summary>Subtle resting dot radius along the centerline while a speaker card holds after a pause.</summary>
	public static float RestingDotRadius( float pitch ) => pitch * 0.16f;
}
