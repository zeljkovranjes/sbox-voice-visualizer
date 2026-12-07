/// <summary>
/// Geometry math for the bottom-aligned vertical spectrum bar visualizer (Style 2):
/// crisp vertical bars resting flush on the bottom edge of the well with optional floating peak caps.
/// </summary>
public static class VoiceVisualizerBarLayout
{
	public const float BarWidthRatio = 0.70f;
	public const float ActiveThreshold = 0.012f;

	/// <summary>Horizontal pitch per bar column filling the usable canvas width.</summary>
	public static float ComputePitch( int width, int columns, float padding )
	{
		if ( columns <= 0 ) return 0f;
		var usableW = width - padding * 2f;
		if ( usableW <= 1f ) return 0f;
		return usableW / columns;
	}

	/// <summary>Pixel width of a single vertical bar.</summary>
	public static float BarWidth( float pitch )
	{
		if ( pitch <= 0f ) return 0f;
		var w = pitch * BarWidthRatio;
		return w < 1.5f ? 1.5f : w;
	}

	/// <summary>Left X coordinate of bar <paramref name="column"/> centered inside the canvas.</summary>
	public static float ColumnLeftX( int width, int columns, float pitch, int column, float barWidth )
	{
		var gridW = columns * pitch;
		var originX = (width - gridW) * 0.5f;
		return originX + column * pitch + (pitch - barWidth) * 0.5f;
	}

	/// <summary>Bottom baseline Y coordinate flush against the bottom edge of the well.</summary>
	public static float BottomY( int height ) => height;

	/// <summary>Height in pixels for a vertical bar rising from the bottom edge up to <paramref name="topPadding"/>.</summary>
	public static float BarHeight( float level, int height, float topPadding )
	{
		if ( level < ActiveThreshold || float.IsNaN( level ) ) return 0f;
		if ( level > 1f ) level = 1f;
		var maxH = height - topPadding;
		if ( maxH <= 1f ) return 0f;
		var h = maxH * (0.08f + level * 0.92f);
		return h < 2f ? 2f : h;
	}
}
