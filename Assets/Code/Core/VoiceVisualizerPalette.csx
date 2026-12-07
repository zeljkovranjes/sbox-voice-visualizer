/// <summary>
/// Colour tokens for the voice visualizer: Superuser's dark neutral surfaces paired with both visualizer spectra:
/// the halftone dot-matrix gradient (pink -> orange -> yellow -> lime -> aqua) and the vibrant spectrum bar
/// gradient (cyan -> green -> yellow -> orange -> crimson).
/// </summary>
public static class VoiceVisualizerPalette
{
	// Superuser dark neutral palette (matches SuperuserPalette.scss: $bg-window #121316, $bg-well #1c1d21, $text #ececee)
	public static Color SurfaceWindow() => new Color( 18f / 255f, 19f / 255f, 22f / 255f, 0.94f );
	public static Color SurfaceWorldBar() => new Color( 18f / 255f, 19f / 255f, 22f / 255f, 0.88f );
	public static Color SurfaceWell() => new Color( 12f / 255f, 13f / 255f, 16f / 255f, 1.0f );
	public static Color SurfaceAvatarWell() => new Color( 28f / 255f, 29f / 255f, 33f / 255f, 1.0f );
	public static Color LineOutline() => new Color( 1f, 1f, 1f, 0.09f );
	public static Color LineOutlineActive() => new Color( 1f, 1f, 1f, 0.24f );
	public static Color TextPrimary() => new Color( 236f / 255f, 236f / 255f, 238f / 255f, 1f );
	public static Color TextSecondary() => new Color( 141f / 255f, 144f / 255f, 152f / 255f, 1f );
	public static Color IdleDotTint() => new Color( 1f, 1f, 1f, 0.14f );
	public static Color AccentLocalMic( float alpha ) => new Color( 85f / 255f, 228f / 255f, 200f / 255f, Clamp01( alpha ) );

	/// <summary>Voice-reactive card outline interpolated between resting hairline and active highlight.</summary>
	public static Color CardOutline( float activity )
	{
		var a = Clamp01( activity );
		return new Color( 1f, 1f, 1f, 0.09f + a * 0.15f );
	}

	/// <summary>Voice-reactive 1px avatar frame colour (subtle aqua when local mic is open silent, crisp white when talking).</summary>
	public static Color AvatarRingTint( float activity, bool micLiveSilent )
	{
		var a = Clamp01( activity );
		if ( micLiveSilent && a < 0.08f )
		{
			return new Color( 85f / 255f, 228f / 255f, 200f / 255f, 0.55f );
		}

		if ( a < 0.02f ) return new Color( 1f, 1f, 1f, 0.08f );
		return new Color( 236f / 255f, 236f / 255f, 238f / 255f, 0.12f + a * 0.56f );
	}

	/// <summary>Returns <paramref name="c"/> with its alpha scaled by <paramref name="alpha"/>.</summary>
	public static Color WithAlpha( Color c, float alpha ) => new Color( c.r, c.g, c.b, Clamp01( alpha ) );

	/// <summary>Lightens <paramref name="c"/> toward white by <paramref name="amount"/> in [0, 1] for shimmer highlights.</summary>
	public static Color Brighten( Color c, float amount )
	{
		var t = Clamp01( amount );
		return new Color(
			c.r + (1f - c.r) * t,
			c.g + (1f - c.g) * t,
			c.b + (1f - c.b) * t,
			c.a );
	}

	// --- Style 1: Halftone dot-matrix spectrum (Row 4, Col 2) ---
	// #FA2957 -> #FB5F3B -> #FB8B24 -> #FEAF17 -> #FECD0E -> #FEFE00 -> #EDFD19 -> #A0F05D -> #75E889 -> #55E4C8
	const int StopCount = 10;

	public static float StopPosition( int index )
	{
		switch ( index )
		{
			case 0: return 0.00f;
			case 1: return 0.12f;
			case 2: return 0.22f;
			case 3: return 0.32f;
			case 4: return 0.42f;
			case 5: return 0.52f;
			case 6: return 0.68f;
			case 7: return 0.80f;
			case 8: return 0.90f;
			default: return 1.00f;
		}
	}

	public static Color StopColor( int index )
	{
		switch ( index )
		{
			case 0: return FromRgb( 250, 41, 87 );
			case 1: return FromRgb( 251, 95, 59 );
			case 2: return FromRgb( 251, 139, 36 );
			case 3: return FromRgb( 254, 175, 23 );
			case 4: return FromRgb( 254, 205, 14 );
			case 5: return FromRgb( 254, 254, 0 );
			case 6: return FromRgb( 237, 253, 25 );
			case 7: return FromRgb( 160, 240, 93 );
			case 8: return FromRgb( 117, 232, 137 );
			default: return FromRgb( 85, 228, 200 );
		}
	}

	/// <summary>Samples the halftone horizontal gradient at normalized position <paramref name="t"/> in [0, 1].</summary>
	public static Color SampleGradient( float t )
	{
		if ( t <= 0f || float.IsNaN( t ) ) return StopColor( 0 );
		if ( t >= 1f ) return StopColor( StopCount - 1 );

		for ( var i = 0; i < StopCount - 1; i++ )
		{
			var p0 = StopPosition( i );
			var p1 = StopPosition( i + 1 );
			if ( t <= p1 )
			{
				var span = p1 - p0;
				var f = span <= 0.0001f ? 0f : (t - p0) / span;
				return LerpColor( StopColor( i ), StopColor( i + 1 ), f );
			}
		}

		return StopColor( StopCount - 1 );
	}

	/// <summary>Fills <paramref name="target"/> with the halftone spectrum colours for <paramref name="columns"/> columns.</summary>
	public static void FillColumnColors( Color[] target, int columns )
	{
		if ( target is null || columns <= 0 ) return;
		var count = Math.Min( columns, target.Length );
		if ( count == 1 )
		{
			target[0] = SampleGradient( 0.5f );
			return;
		}

		var denom = (float)(count - 1);
		for ( var i = 0; i < count; i++ )
		{
			target[i] = SampleGradient( i / denom );
		}
	}

	// --- Style 2: Bottom-aligned spectrum bars (Row 1, Col 3 foreground spectrum) ---
	// #39C0DD -> #61D58E -> #B6E352 -> #FADE22 -> #F5A01F -> #F46038 -> #F31F5A
	const int BarFrontStopCount = 7;

	static float BarFrontPos( int index )
	{
		switch ( index )
		{
			case 0: return 0.00f;
			case 1: return 0.17f;
			case 2: return 0.33f;
			case 3: return 0.50f;
			case 4: return 0.67f;
			case 5: return 0.83f;
			default: return 1.00f;
		}
	}

	static Color BarFrontColor( int index )
	{
		switch ( index )
		{
			case 0: return FromRgb( 57, 192, 221 );   // #39C0DD cyan
			case 1: return FromRgb( 97, 213, 142 );   // #61D58E mint green
			case 2: return FromRgb( 182, 227, 82 );   // #B6E352 lime
			case 3: return FromRgb( 250, 222, 34 );   // #FADE22 yellow
			case 4: return FromRgb( 245, 160, 31 );   // #F5A01F amber-orange
			case 5: return FromRgb( 244, 96, 56 );    // #F46038 coral orange
			default: return FromRgb( 243, 31, 90 );   // #F31F5A crimson-pink
		}
	}

	/// <summary>Samples the vibrant cyan-to-crimson spectrum bar gradient at <paramref name="t"/> in [0, 1].</summary>
	public static Color SampleBarFrontGradient( float t )
	{
		if ( t <= 0f || float.IsNaN( t ) ) return BarFrontColor( 0 );
		if ( t >= 1f ) return BarFrontColor( BarFrontStopCount - 1 );

		for ( var i = 0; i < BarFrontStopCount - 1; i++ )
		{
			var p0 = BarFrontPos( i );
			var p1 = BarFrontPos( i + 1 );
			if ( t <= p1 )
			{
				var span = p1 - p0;
				var f = span <= 0.0001f ? 0f : (t - p0) / span;
				return LerpColor( BarFrontColor( i ), BarFrontColor( i + 1 ), f );
			}
		}

		return BarFrontColor( BarFrontStopCount - 1 );
	}

	/// <summary>Precomputes the spectrum bar colours for <paramref name="columns"/> columns.</summary>
	public static void FillBarColors( Color[] front, int columns )
	{
		if ( front is null || columns <= 0 ) return;
		var count = Math.Min( columns, front.Length );
		if ( count == 1 )
		{
			front[0] = SampleBarFrontGradient( 0.5f );
			return;
		}

		var denom = (float)(count - 1);
		for ( var i = 0; i < count; i++ )
		{
			front[i] = SampleBarFrontGradient( i / denom );
		}
	}

	static float Clamp01( float value )
	{
		if ( float.IsNaN( value ) || value <= 0f ) return 0f;
		if ( value >= 1f ) return 1f;
		return value;
	}

	static Color FromRgb( int r, int g, int b ) => new Color( r / 255f, g / 255f, b / 255f, 1f );

	static Color LerpColor( Color a, Color b, float t )
	{
		return new Color(
			a.r + (b.r - a.r) * t,
			a.g + (b.g - a.g) * t,
			a.b + (b.b - a.b) * t,
			a.a + (b.a - a.a) * t );
	}
}
