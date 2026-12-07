/// <summary>Engine-free tests for <see cref="VoiceVisualizerPalette"/> gradient stops and Superuser dark tokens.</summary>
public static class VoiceVisualizerPaletteTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();

		// Leftmost stop matches hot pink #FA2957
		var left = VoiceVisualizerPalette.SampleGradient( 0f );
		if ( !Near( left.r, 250f / 255f ) || !Near( left.g, 41f / 255f ) || !Near( left.b, 87f / 255f ) )
			fail.Add( $"t=0 should be #FA2957, got ({left.r},{left.g},{left.b})" );

		// Mid stop matches electric yellow #FEFE00
		var mid = VoiceVisualizerPalette.SampleGradient( 0.52f );
		if ( !Near( mid.r, 254f / 255f ) || !Near( mid.g, 254f / 255f ) || !Near( mid.b, 0f ) )
			fail.Add( $"t=0.52 should be #FEFE00, got ({mid.r},{mid.g},{mid.b})" );

		// Rightmost stop matches vibrant aqua #55E4C8
		var right = VoiceVisualizerPalette.SampleGradient( 1f );
		if ( !Near( right.r, 85f / 255f ) || !Near( right.g, 228f / 255f ) || !Near( right.b, 200f / 255f ) )
			fail.Add( $"t=1 should be #55E4C8, got ({right.r},{right.g},{right.b})" );

		// Out-of-bounds and NaN clamp cleanly
		var neg = VoiceVisualizerPalette.SampleGradient( -2f );
		if ( !Near( neg.r, left.r ) ) fail.Add( "negative t should clamp to stop 0" );
		var over = VoiceVisualizerPalette.SampleGradient( 5f );
		if ( !Near( over.b, right.b ) ) fail.Add( "t>1 should clamp to final stop" );

		// FillColumnColors spans full gradient
		var colors = new Color[32];
		VoiceVisualizerPalette.FillColumnColors( colors, 32 );
		if ( !Near( colors[0].r, left.r ) || !Near( colors[31].b, right.b ) )
			fail.Add( "FillColumnColors endpoints should match stops 0 and 9" );

		// Superuser window surface matches #121316
		var bg = VoiceVisualizerPalette.SurfaceWindow();
		if ( !Near( bg.r, 18f / 255f ) || !Near( bg.g, 19f / 255f ) || !Near( bg.b, 22f / 255f ) )
			fail.Add( "SurfaceWindow should match Superuser #121316" );

		return fail;
	}

	static bool Near( float a, float b ) => MathF.Abs( a - b ) < 0.01f;
}
