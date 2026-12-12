/// <summary>
/// Saturated colours for every visualizer style, sampled from the reference sheet and pushed to full brightness so
/// they read on the dark card. <c>u</c> is the horizontal position in [0, 1].
/// </summary>
public static class VoiceVisualizerStylePalette
{
	/// <summary>Main colour of <paramref name="style"/> at <paramref name="u"/>: dots, bars, inner layers, strands.</summary>
	public static Color Primary( string style, float u )
	{
		if ( style == VoiceVisualizerStyles.Halftone ) return VoiceVisualizerPalette.SampleGradient( u );
		if ( style == VoiceVisualizerStyles.Bars ) return VoiceVisualizerPalette.SampleBarFrontGradient( u );
		if ( style == VoiceVisualizerStyles.Ember ) return Ramp3( u, Rgb( 255, 106, 26 ), Rgb( 255, 150, 36 ), Rgb( 255, 196, 64 ) );
		if ( style == VoiceVisualizerStyles.Led ) return Ramp4( u, Rgb( 24, 240, 200 ), Rgb( 156, 255, 58 ), Rgb( 255, 226, 31 ), Rgb( 255, 138, 31 ) );
		if ( style == VoiceVisualizerStyles.Glow ) return Ramp3( u, Rgb( 47, 107, 255 ), Rgb( 122, 92, 255 ), Rgb( 200, 77, 255 ) );
		if ( style == VoiceVisualizerStyles.Needles ) return Ramp3( u, Rgb( 255, 46, 142 ), Rgb( 255, 64, 170 ), Rgb( 255, 92, 200 ) );
		if ( style == VoiceVisualizerStyles.Ribbon ) return Ramp3( u, Rgb( 217, 77, 255 ), Rgb( 138, 92, 255 ), Rgb( 79, 155, 255 ) );
		if ( style == VoiceVisualizerStyles.Bloom ) return Ramp3( u, Rgb( 178, 70, 255 ), Rgb( 150, 76, 255 ), Rgb( 120, 90, 255 ) );
		if ( style == VoiceVisualizerStyles.Strings || style == VoiceVisualizerStyles.Lens ) return Rainbow( u );
		if ( style == VoiceVisualizerStyles.Hills ) return Ramp3( u, Rgb( 208, 77, 255 ), Rgb( 122, 99, 255 ), Rgb( 47, 184, 255 ) );
		if ( style == VoiceVisualizerStyles.Tide ) return Rgb( 25, 230, 230 );
		if ( style == VoiceVisualizerStyles.Peaks ) return Rgb( 18, 240, 216 );
		if ( style == VoiceVisualizerStyles.Skyline ) return Rgb( 255, 43, 126 );
		if ( style == VoiceVisualizerStyles.Helix ) return Rgb( 34, 228, 255 );
		if ( style == VoiceVisualizerStyles.Contour ) return Rgb( 255, 184, 31 );
		if ( style == VoiceVisualizerStyles.Dots ) return Rgb( 255, 138, 31 );
		if ( style == VoiceVisualizerStyles.Scroll ) return Ramp2( u, Rgb( 255, 46, 154 ), Rgb( 255, 110, 199 ) );
		if ( style == VoiceVisualizerStyles.Scope || style == VoiceVisualizerStyles.Phase ) return Rgb( 255, 46, 154 );
		if ( style == VoiceVisualizerStyles.Vu ) return Ramp2( u, Rgb( 255, 46, 154 ), Rgb( 255, 110, 199 ) );
		return VoiceVisualizerPalette.SampleGradient( u );
	}

	/// <summary>The colour of a <see cref="VoiceVisualizerConfig.TintChoices"/> key (white for unknown keys).</summary>
	public static Color TintColor( string tint )
	{
		if ( tint == "magenta" ) return Rgb( 255, 43, 214 );
		if ( tint == "cyan" ) return Rgb( 34, 227, 255 );
		if ( tint == "gold" ) return Rgb( 255, 194, 51 );
		if ( tint == "lime" ) return Rgb( 140, 255, 58 );
		if ( tint == "crimson" ) return Rgb( 255, 43, 74 );
		if ( tint == "violet" ) return Rgb( 155, 92, 255 );
		if ( tint == "ice" ) return Rgb( 207, 239, 255 );
		return Rgb( 255, 255, 255 );
	}

	/// <summary>Second colour of <paramref name="style"/>: LED caps, outer ribbon, lower echoes, back areas, second strands.</summary>
	public static Color Secondary( string style, float u )
	{
		if ( style == VoiceVisualizerStyles.Led ) return Ramp2( u, Rgb( 176, 77, 255 ), Rgb( 90, 124, 255 ) );
		if ( style == VoiceVisualizerStyles.Ribbon ) return Ramp2( u, Rgb( 255, 31, 122 ), Rgb( 235, 24, 140 ) );
		if ( style == VoiceVisualizerStyles.Bloom ) return Rgb( 255, 45, 122 );
		if ( style == VoiceVisualizerStyles.Strings ) return Ramp2( u, Rgb( 170, 77, 255 ), Rgb( 120, 90, 255 ) );
		if ( style == VoiceVisualizerStyles.Tide ) return Rgb( 255, 31, 122 );
		if ( style == VoiceVisualizerStyles.Peaks ) return Rgb( 14, 140, 160 );
		if ( style == VoiceVisualizerStyles.Skyline ) return Rgb( 22, 178, 196 );
		if ( style == VoiceVisualizerStyles.Helix ) return Rgb( 255, 63, 210 );
		if ( style == VoiceVisualizerStyles.Phase ) return Rgb( 255, 110, 199 );
		return Primary( style, u );
	}

	/// <summary>Accent of <paramref name="style"/>: centre lines, outline strokes, the bloom core.</summary>
	public static Color Accent( string style )
	{
		if ( style == VoiceVisualizerStyles.Led ) return Rgb( 255, 46, 99 );
		if ( style == VoiceVisualizerStyles.Glow ) return Rgb( 94, 231, 255 );
		if ( style == VoiceVisualizerStyles.Bloom ) return Rgb( 79, 141, 255 );
		if ( style == VoiceVisualizerStyles.Lens ) return Rgb( 255, 61, 110 );
		if ( style == VoiceVisualizerStyles.Tide ) return Rgb( 107, 251, 255 );
		if ( style == VoiceVisualizerStyles.Peaks || style == VoiceVisualizerStyles.Skyline ) return Rgb( 91, 255, 255 );
		if ( style == VoiceVisualizerStyles.Scope ) return Rgb( 255, 120, 214 );
		return Primary( style, 0.5f );
	}

	/// <summary>Second accent of <paramref name="style"/>: the lower outline of <c>tide</c>.</summary>
	public static Color AccentLow( string style )
	{
		if ( style == VoiceVisualizerStyles.Tide ) return Rgb( 255, 90, 174 );
		return Accent( style );
	}

	/// <summary>Colour of row or ring <paramref name="index"/> of <paramref name="count"/> (0 = top row, outer ring).</summary>
	public static Color Layer( string style, int index, int count )
	{
		var t = count <= 1 ? 0f : index / (float)(count - 1);
		if ( style == VoiceVisualizerStyles.Contour )
		{
			return Ramp4( t, Rgb( 255, 90, 31 ), Rgb( 255, 170, 31 ), Rgb( 255, 232, 61 ), Rgb( 120, 255, 80 ) );
		}

		// Dotted rows run red at the top through orange and yellow to green at the bottom
		return Ramp6( t, Rgb( 255, 46, 77 ), Rgb( 255, 90, 46 ), Rgb( 255, 150, 31 ), Rgb( 255, 210, 31 ), Rgb( 170, 255, 70 ), Rgb( 46, 240, 200 ) );
	}

	/// <summary>Fills <paramref name="target"/> with <see cref="Primary"/> (or <see cref="Secondary"/>) across <paramref name="columns"/>.</summary>
	public static void Fill( Color[] target, string style, int columns, bool secondary )
	{
		if ( target is null || columns <= 0 ) return;
		var count = Math.Min( columns, target.Length );
		var denom = count > 1 ? (float)(count - 1) : 1f;
		for ( var i = 0; i < count; i++ )
		{
			var u = count > 1 ? i / denom : 0.5f;
			target[i] = secondary ? Secondary( style, u ) : Primary( style, u );
		}
	}

	static Color Rainbow( float u )
	{
		return Ramp6( u, Rgb( 255, 46, 160 ), Rgb( 255, 122, 31 ), Rgb( 255, 224, 31 ), Rgb( 107, 255, 79 ), Rgb( 31, 232, 255 ), Rgb( 122, 107, 255 ) );
	}

	static Color Rgb( int r, int g, int b ) => VoiceVisualizerPalette.FromRgb( r, g, b );

	static Color Ramp2( float u, Color a, Color b ) => VoiceVisualizerPalette.LerpColor( a, b, Clamp01( u ) );

	static Color Ramp3( float u, Color a, Color b, Color c )
	{
		var t = Clamp01( u ) * 2f;
		if ( t <= 1f ) return VoiceVisualizerPalette.LerpColor( a, b, t );
		return VoiceVisualizerPalette.LerpColor( b, c, t - 1f );
	}

	static Color Ramp4( float u, Color a, Color b, Color c, Color d )
	{
		var t = Clamp01( u ) * 3f;
		if ( t <= 1f ) return VoiceVisualizerPalette.LerpColor( a, b, t );
		if ( t <= 2f ) return VoiceVisualizerPalette.LerpColor( b, c, t - 1f );
		return VoiceVisualizerPalette.LerpColor( c, d, t - 2f );
	}

	static Color Ramp6( float u, Color a, Color b, Color c, Color d, Color e, Color f )
	{
		var t = Clamp01( u ) * 5f;
		if ( t <= 1f ) return VoiceVisualizerPalette.LerpColor( a, b, t );
		if ( t <= 2f ) return VoiceVisualizerPalette.LerpColor( b, c, t - 1f );
		if ( t <= 3f ) return VoiceVisualizerPalette.LerpColor( c, d, t - 2f );
		if ( t <= 4f ) return VoiceVisualizerPalette.LerpColor( d, e, t - 3f );
		return VoiceVisualizerPalette.LerpColor( e, f, t - 4f );
	}

	static float Clamp01( float value )
	{
		if ( float.IsNaN( value ) || value <= 0f ) return 0f;
		if ( value >= 1f ) return 1f;
		return value;
	}
}
