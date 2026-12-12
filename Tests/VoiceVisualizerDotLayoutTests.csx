/// <summary>Engine-free tests for <see cref="VoiceVisualizerDotLayout"/> mirrored symmetry, tapering, peak row, and full-width fitting.</summary>
public static class VoiceVisualizerDotLayoutTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();
		var pitch = VoiceVisualizerDotLayout.ComputePitch( 260, 75, 28, 4, 2.5f );
		if ( pitch <= 6f || pitch > 10f ) fail.Add( $"unexpected pitch {pitch} for 260x75 28x8 grid" );

		// Vertical symmetry around centerline
		var centerY = 75f * 0.5f;
		for ( var r = 0; r < 4; r++ )
		{
			var up = VoiceVisualizerDotLayout.RowCenterY( 75, pitch, r, true );
			var dn = VoiceVisualizerDotLayout.RowCenterY( 75, pitch, r, false );
			if ( MathF.Abs( (centerY - up) - (dn - centerY) ) > 0.001f )
				fail.Add( $"row {r} not symmetric around centerY: up={up} dn={dn}" );
		}

		// Zero / below-threshold level yields zero radius
		if ( VoiceVisualizerDotLayout.DotRadius( 0f, 0, 4, pitch ) != 0f )
			fail.Add( "level=0 should yield radius 0" );

		// High level yields full interior dots and smaller tapered outer tip dot
		var r0 = VoiceVisualizerDotLayout.DotRadius( 0.85f, 0, 4, pitch );
		var r1 = VoiceVisualizerDotLayout.DotRadius( 0.85f, 1, 4, pitch );
		var r2 = VoiceVisualizerDotLayout.DotRadius( 0.85f, 2, 4, pitch );
		var r3 = VoiceVisualizerDotLayout.DotRadius( 0.85f, 3, 4, pitch );
		if ( r0 <= 0f || MathF.Abs( r0 - r1 ) > 0.001f ) fail.Add( "inner dots at high level should share full radius" );
		if ( r3 >= r0 ) fail.Add( $"outermost tip dot should taper smaller than inner dot (r3={r3}, r0={r0})" );
		if ( r2 <= 0f ) fail.Add( "row 2 should be active at level 0.85" );

		// Monotonic non-increasing radius moving outward from centerline
		var prev = VoiceVisualizerDotLayout.DotRadius( 0.65f, 0, 4, pitch );
		for ( var r = 1; r < 4; r++ )
		{
			var cur = VoiceVisualizerDotLayout.DotRadius( 0.65f, r, 4, pitch );
			if ( cur > prev + 0.0001f ) fail.Add( $"radius increased outward at row {r}: {cur} > {prev}" );
			prev = cur;
		}

		// Peak row index bounds
		if ( VoiceVisualizerDotLayout.PeakRowIndex( 0f, 4 ) != -1 ) fail.Add( "PeakRowIndex(0) should be -1" );
		if ( VoiceVisualizerDotLayout.PeakRowIndex( 1f, 4 ) != 3 ) fail.Add( "PeakRowIndex(1, 4) should be 3" );

		// Full-width expansion fills the 456x80 full-format canvas with more circular columns than default 28
		var fullCols = VoiceVisualizerDotLayout.EffectiveColumns( 456, 80, 28, 4, 2.5f, true );
		if ( fullCols <= 28 || fullCols > VoiceVisualizerConfig.MaxColumns )
			fail.Add( $"full-format EffectiveColumns should expand past 28 (got {fullCols})" );

		return fail;
	}
}
