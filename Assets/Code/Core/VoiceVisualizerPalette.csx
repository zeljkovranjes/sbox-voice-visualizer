/// <summary>
/// Colour tokens for the voice visualizer: Superuser's dark neutral surfaces paired with the vibrant pink-orange-yellow-lime-aqua
/// horizontal spectrum gradient of the halftone dot-matrix waveform.
/// </summary>
public static class VoiceVisualizerPalette
{
	// Superuser dark neutral palette (matches SuperuserPalette.scss: $bg-window #121316, $bg-well #1c1d21, $text #ececee)
	public static Color SurfaceWindow() => new Color( 18f / 255f, 19f / 255f, 22f / 255f, 0.94f );
	public static Color SurfaceWell() => new Color( 12f / 255f, 13f / 255f, 16f / 255f, 1.0f );
	public static Color SurfaceAvatarWell() => new Color( 28f / 255f, 29f / 255f, 33f / 255f, 1.0f );
	public static Color LineOutline() => new Color( 1f, 1f, 1f, 0.09f );
	public static Color LineOutlineActive() => new Color( 1f, 1f, 1f, 0.18f );
	public static Color TextPrimary() => new Color( 236f / 255f, 236f / 255f, 238f / 255f, 1f );
	public static Color TextSecondary() => new Color( 141f / 255f, 144f / 255f, 152f / 255f, 1f );
	public static Color IdleDotTint() => new Color( 1f, 1f, 1f, 0.14f );

	// 10-stop horizontal spectrum sampled from the target waveform:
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

	/// <summary>Samples the vibrant horizontal gradient at normalized position <paramref name="t"/> in [0, 1].</summary>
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

	/// <summary>Fills <paramref name="target"/> with the spectrum colours for <paramref name="columns"/> columns.</summary>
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
