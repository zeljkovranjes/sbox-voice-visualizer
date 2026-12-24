/// <summary>Engine-free tests for the colours: hex, ramps, custom colours, and that every style stays vivid.</summary>
public static class VoiceVisualizerPaletteTests
{
	static float Saturation( Color c )
	{
		var max = MathF.Max( c.r, MathF.Max( c.g, c.b ) );
		var min = MathF.Min( c.r, MathF.Min( c.g, c.b ) );
		return max <= 0f ? 0f : (max - min) / max;
	}

	public static List<string> Run()
	{
		var fail = new List<string>();
		foreach ( var text in new[] { "ff8800", "#FF8800", "#ff8800" } )
		{
			var c = VoiceVisualizerPalette.FromHex( text );
			if ( !VoiceVisualizerPalette.IsHex( text ) || MathF.Abs( c.g - 136f / 255f ) > 0.001f || c.r != 1f || c.b != 0f ) fail.Add( $"{text} should parse, got {c.r} {c.g} {c.b}" );
		}

		foreach ( var text in new[] { "", null, "#ff88", "#ff88000", "gg0000", "##ff880" } )
		{
			if ( VoiceVisualizerPalette.IsHex( text ) ) fail.Add( $"{text} is no colour" );
		}

		var ink = new VoiceVisualizerInk();
		for ( var s = 0; s < VoiceVisualizerStyles.Count; s++ )
		{
			var style = VoiceVisualizerStyles.At( s );
			ink.Mix( style, VoiceVisualizerConfig.TintNatural, 28 );
			for ( var i = 0; i < 28; i++ )
			{
				var brightest = MathF.Max( ink.Main[i].r, MathF.Max( ink.Main[i].g, ink.Main[i].b ) );
				if ( Saturation( ink.Main[i] ) < 0.55f || brightest < 0.85f ) fail.Add( $"{style} column {i} is dull: {ink.Main[i].r} {ink.Main[i].g} {ink.Main[i].b}" );
			}

			// A custom colour repaints every style, and its layers stay apart where the style has two
			ink.Mix( style, "#2080ff", 28 );
			var main = ink.Main[14];
			if ( main.b <= main.r || main.b <= main.g * 0.99f ) fail.Add( $"{style} in blue isn't blue: {main.r} {main.g} {main.b}" );
		}

		ink.Mix( VoiceVisualizerStyles.Ribbon, "crimson", 28 );
		var a = ink.Main[14];
		var b = ink.Second[14];
		if ( MathF.Abs( a.r - b.r ) + MathF.Abs( a.g - b.g ) + MathF.Abs( a.b - b.b ) < 0.08f ) fail.Add( "a tinted ribbon should keep its two layers apart" );
		return fail;
	}
}
