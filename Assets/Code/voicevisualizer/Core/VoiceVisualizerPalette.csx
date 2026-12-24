/// <summary>
/// The colours: the card's dark surfaces (Superuser's neutrals) and each style's own colours, taken from the design
/// sheet the styles follow and pushed to full brightness so they glow on the dark card. Engine-free.
/// </summary>
public static class VoiceVisualizerPalette
{
	public static Color SurfaceWindow() => new Color( 18f / 255f, 19f / 255f, 22f / 255f, 0.94f );
	public static Color SurfaceWell() => new Color( 12f / 255f, 13f / 255f, 16f / 255f, 1f );
	public static Color SurfaceAvatarWell() => new Color( 28f / 255f, 29f / 255f, 33f / 255f, 1f );
	public static Color LineOutline() => new Color( 1f, 1f, 1f, 0.09f );
	public static Color TextPrimary() => new Color( 236f / 255f, 236f / 255f, 238f / 255f, 1f );
	public static Color TextSecondary() => new Color( 141f / 255f, 144f / 255f, 152f / 255f, 1f );
	public static Color MicOpen() => new Color( 85f / 255f, 228f / 255f, 200f / 255f, 0.6f );

	/// <summary>The style's main colours across its width (or down its rows), left to right, as hex.</summary>
	public static string Main( string style )
	{
		if ( style == VoiceVisualizerStyles.Ember ) return "FF6A1A,FF9624,FFC440";
		if ( style == VoiceVisualizerStyles.Bars ) return "39C0DD,3DE38A,A8F03A,FADE22,F5A01F,F46038,F31F5A";
		if ( style == VoiceVisualizerStyles.Led ) return "18F0C8,4CF58C,B4FF3A,FFE21F,FFB01F,FF8A1F";
		if ( style == VoiceVisualizerStyles.Glow ) return "3F8CFF,7A6CFF,C84DFF";
		if ( style == VoiceVisualizerStyles.Needles ) return "FF62C4,FF55BB,FF74CC";
		if ( style == VoiceVisualizerStyles.Ribbon ) return "D94DFF,9A5CFF,4F9BFF";
		if ( style == VoiceVisualizerStyles.Bloom ) return "C24DFF,6F5CFF,2FA8FF";
		if ( style == VoiceVisualizerStyles.Strings ) return "FF2EA0,FF7A1F,FFE01F,6BFF4F,1FE8FF";
		if ( style == VoiceVisualizerStyles.Lens ) return "1FD8FF,4FF58A,E8FF2E,FFA81F,FF2E5E";
		if ( style == VoiceVisualizerStyles.Hills ) return "F04DFF,8F5CFF,2FA8FF";
		if ( style == VoiceVisualizerStyles.Dots ) return "FF2E4D,FF5A2E,FF961F,FFC01F";
		if ( style == VoiceVisualizerStyles.Tide || style == VoiceVisualizerStyles.Peaks || style == VoiceVisualizerStyles.Skyline ) return "14F0E0";
		if ( style == VoiceVisualizerStyles.Helix ) return "22E4FF,4F8CFF,B94DFF,FF3FB4";
		if ( style == VoiceVisualizerStyles.Contour ) return "FF6A1F,FFB81F,F4FF2E,7DFF5A,1FE8C8";
		if ( style == VoiceVisualizerStyles.Scroll || style == VoiceVisualizerStyles.Vu ) return "FF2E9A,FF6EC7";
		if ( style == VoiceVisualizerStyles.Scope || style == VoiceVisualizerStyles.Phase ) return "FF2E9A";
		return "FA2957,FB5F3B,FB8B24,FEAF17,FECD0E,FEFE00,EDFD19,A0F05D,75E889,55E4C8";
	}

	/// <summary>Its second colours: what stands behind or beyond the main shape.</summary>
	public static string Second( string style )
	{
		if ( style == VoiceVisualizerStyles.Led ) return "B84DFF,5A8CFF";
		if ( style == VoiceVisualizerStyles.Glow ) return "2FF0DC";
		if ( style == VoiceVisualizerStyles.Needles ) return "F0147C,FF2E8E";
		if ( style == VoiceVisualizerStyles.Ribbon || style == VoiceVisualizerStyles.Bloom ) return "FF1464,E0148C";
		if ( style == VoiceVisualizerStyles.Strings ) return "D04DFF,6A6CFF";
		if ( style == VoiceVisualizerStyles.Hills ) return "8A1EFF";
		if ( style == VoiceVisualizerStyles.Dots ) return "2EF0C8,FFE21F,FF8A1F,FF2E5E";
		if ( style == VoiceVisualizerStyles.Tide || style == VoiceVisualizerStyles.Skyline ) return "FF1478";
		if ( style == VoiceVisualizerStyles.Phase ) return "FF6EC7";
		return Main( style );
	}

	/// <summary>The line drawn along or over the shape.</summary>
	public static string Line( string style )
	{
		if ( style == VoiceVisualizerStyles.Led || style == VoiceVisualizerStyles.Lens ) return "FF2E63";
		if ( style == VoiceVisualizerStyles.Glow ) return "2FF0DC";
		if ( style == VoiceVisualizerStyles.Skyline ) return "FF5AAE";
		if ( style == VoiceVisualizerStyles.Tide || style == VoiceVisualizerStyles.Peaks ) return "5BFFFF";
		if ( style == VoiceVisualizerStyles.Scope ) return "FF8ADC";
		return Main( style );
	}

	/// <summary>The hex of a named colour in <see cref="VoiceVisualizerConfig.TintChoices"/>, or "" for natural.</summary>
	public static string NamedTint( string tint )
	{
		if ( tint == "magenta" ) return "FF2BD6";
		if ( tint == "cyan" ) return "22E3FF";
		if ( tint == "gold" ) return "FFC233";
		if ( tint == "lime" ) return "8CFF3A";
		if ( tint == "crimson" ) return "FF2B4A";
		if ( tint == "violet" ) return "9B5CFF";
		if ( tint == "ice" ) return "CFEFFF";
		return "";
	}

	/// <summary>Six hex digits, with or without a #.</summary>
	public static bool IsHex( string text )
	{
		var value = text ?? "";
		if ( value.StartsWith( "#" ) ) value = value.Substring( 1 );
		if ( value.Length != 6 ) return false;
		for ( var i = 0; i < 6; i++ )
		{
			if ( Digit( value[i] ) < 0 ) return false;
		}

		return true;
	}

	/// <summary>The colour of six hex digits; white when it isn't one.</summary>
	public static Color FromHex( string text )
	{
		if ( !IsHex( text ) ) return Color.White;
		var value = text.StartsWith( "#" ) ? text.Substring( 1 ) : text;
		return new Color( Byte( value, 0 ), Byte( value, 2 ), Byte( value, 4 ), 1f );
	}

	static float Byte( string value, int at ) => (Digit( value[at] ) * 16 + Digit( value[at + 1] )) / 255f;

	static int Digit( char c )
	{
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}

	/// <summary>Comma separated hex colours.</summary>
	public static Color[] Stops( string list )
	{
		var parts = list.Split( ',' );
		var stops = new Color[parts.Length];
		for ( var i = 0; i < parts.Length; i++ ) stops[i] = FromHex( parts[i] );
		return stops;
	}

	/// <summary>The colour at <paramref name="u"/> (0 to 1) of evenly spaced stops.</summary>
	public static Color Ramp( Color[] stops, float u )
	{
		if ( stops.Length == 1 ) return stops[0];
		var at = Math.Clamp( u, 0f, 1f ) * (stops.Length - 1);
		var i = Math.Min( (int)at, stops.Length - 2 );
		return Blend( stops[i], stops[i + 1], at - i );
	}

	public static Color Blend( Color a, Color b, float t )
		=> new Color( a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t );

	public static Color Brighten( Color c, float amount ) => Blend( c, new Color( 1f, 1f, 1f, c.a ), Math.Clamp( amount, 0f, 1f ) );

	public static Color WithAlpha( Color c, float alpha ) => new Color( c.r, c.g, c.b, Math.Clamp( alpha, 0f, 1f ) );

	/// <summary>More contrast and a third more saturation, once per colour instead of once per pixel.</summary>
	public static Color Vivid( Color c )
	{
		var r = (c.r - 0.5f) * 1.06f + 0.5f;
		var g = (c.g - 0.5f) * 1.06f + 0.5f;
		var b = (c.b - 0.5f) * 1.06f + 0.5f;
		var grey = r * 0.2126f + g * 0.7152f + b * 0.0722f;
		return new Color( Lift( r, grey ), Lift( g, grey ), Lift( b, grey ), c.a );
	}

	static float Lift( float value, float grey ) => Math.Clamp( grey + (value - grey) * 1.3f, 0f, 1f );

	/// <summary>
	/// <paramref name="c"/> repainted in <paramref name="tint"/>: the darker colours of a style become a deeper shade of
	/// it and the light ones a lighter shade, so its layers stay apart.
	/// </summary>
	public static Color Dye( Color c, Color tint )
	{
		var light = Math.Clamp( (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f - 0.5f) * 1.8f + 0.5f, 0f, 1f );
		var deep = new Color( tint.r * 0.62f, tint.g * 0.62f, tint.b * 0.62f, c.a );
		var pale = Brighten( WithAlpha( tint, c.a ), 0.4f );
		return light < 0.5f ? Blend( deep, WithAlpha( tint, c.a ), light * 2f ) : Blend( WithAlpha( tint, c.a ), pale, light * 2f - 1f );
	}
}
