/// <summary>Engine-free tests for <see cref="VoiceVisualizerPalette"/> halftone, spectrum bar, and Superuser dark tokens.</summary>
public static class VoiceVisualizerPaletteTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();

		// Style 1 (Halftone): #FA2957 -> #FEFE00 -> #55E4C8
		var left = VoiceVisualizerPalette.SampleGradient( 0f );
		if ( !Near( left.r, 250f / 255f ) || !Near( left.g, 41f / 255f ) || !Near( left.b, 87f / 255f ) )
			fail.Add( "halftone gradient start should match #FA2957" );

		var mid = VoiceVisualizerPalette.SampleGradient( 0.52f );
		if ( !Near( mid.r, 254f / 255f ) || !Near( mid.g, 254f / 255f ) || !Near( mid.b, 0f ) )
			fail.Add( "halftone gradient mid should match #FEFE00" );

		var right = VoiceVisualizerPalette.SampleGradient( 1f );
		if ( !Near( right.r, 85f / 255f ) || !Near( right.g, 228f / 255f ) || !Near( right.b, 200f / 255f ) )
			fail.Add( "halftone gradient end should match #55E4C8" );

		// Style 2 (Bottom-aligned spectrum bars): cyan #39C0DD -> yellow #FADE22 -> crimson #F31F5A
		var barL = VoiceVisualizerPalette.SampleBarFrontGradient( 0f );
		if ( !Near( barL.r, 57f / 255f ) || !Near( barL.g, 192f / 255f ) || !Near( barL.b, 221f / 255f ) )
			fail.Add( "bars front start should match #39C0DD" );

		var barM = VoiceVisualizerPalette.SampleBarFrontGradient( 0.50f );
		if ( !Near( barM.r, 250f / 255f ) || !Near( barM.g, 222f / 255f ) || !Near( barM.b, 34f / 255f ) )
			fail.Add( "bars front mid should match #FADE22" );

		var barR = VoiceVisualizerPalette.SampleBarFrontGradient( 1f );
		if ( !Near( barR.r, 243f / 255f ) || !Near( barR.g, 31f / 255f ) || !Near( barR.b, 90f / 255f ) )
			fail.Add( "bars front end should match #F31F5A" );

		var fArr = new Color[16];
		VoiceVisualizerStylePalette.Fill( fArr, VoiceVisualizerStyles.Bars, 16, false );
		if ( !Near( fArr[0].r, barL.r ) || !Near( fArr[15].r, barR.r ) )
			fail.Add( "bars column colours should span the full front gradient" );

		// Every style stays vibrant: each sampled colour has a bright, saturated dominant channel
		for ( var s = 0; s < VoiceVisualizerStyles.Count; s++ )
		{
			var style = VoiceVisualizerStyles.At( s );
			for ( var k = 0; k <= 4; k++ )
			{
				var u = k / 4f;
				if ( !Vibrant( VoiceVisualizerStylePalette.Primary( style, u ) ) ) fail.Add( $"{style} primary at {u:0.##} is not vibrant" );
				if ( !Vibrant( VoiceVisualizerStylePalette.Secondary( style, u ) ) ) fail.Add( $"{style} secondary at {u:0.##} is not vibrant" );
			}

			if ( !Vibrant( VoiceVisualizerStylePalette.Accent( style ) ) ) fail.Add( $"{style} accent is not vibrant" );
			for ( var layer = 0; layer < 7; layer++ )
			{
				if ( !Vibrant( VoiceVisualizerStylePalette.Layer( style, layer, 7 ) ) ) fail.Add( $"{style} layer {layer} is not vibrant" );
			}
		}

		// Superuser dark surface token (#121316) and reactive outline
		var bg = VoiceVisualizerPalette.SurfaceWindow();
		if ( !Near( bg.r, 18f / 255f ) || !Near( bg.g, 19f / 255f ) || !Near( bg.b, 22f / 255f ) )
			fail.Add( "SurfaceWindow should match Superuser #121316" );

		if ( VoiceVisualizerPalette.CardOutline( 1f ).a <= VoiceVisualizerPalette.CardOutline( 0f ).a )
			fail.Add( "CardOutline alpha should increase with voice activity" );

		return fail;
	}

	static bool Near( float a, float b ) => MathF.Abs( a - b ) < 0.01f;

	static bool Vibrant( Color c )
	{
		var max = MathF.Max( c.r, MathF.Max( c.g, c.b ) );
		var min = MathF.Min( c.r, MathF.Min( c.g, c.b ) );
		return max >= 0.6f && max - min >= 0.45f;
	}
}
