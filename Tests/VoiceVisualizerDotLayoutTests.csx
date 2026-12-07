/// <summary>Engine-free tests for <see cref="VoiceVisualizerDotLayout"/> mirrored symmetry and halftone radius tapering.</summary>
public static class VoiceVisualizerDotLayoutTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();
		var pitch = VoiceVisualizerDotLayout.ComputePitch( 320, 112, 32, 6, 4f );
		if ( pitch <= 6f || pitch > 10f ) fail.Add( $"unexpected pitch {pitch} for 320x112 32x12 grid" );

		// Vertical symmetry around centerline
		var centerY = 112f * 0.5f;
		for ( var r = 0; r < 6; r++ )
		{
			var up = VoiceVisualizerDotLayout.RowCenterY( 112, pitch, r, true );
			var dn = VoiceVisualizerDotLayout.RowCenterY( 112, pitch, r, false );
			if ( MathF.Abs( (centerY - up) - (dn - centerY) ) > 0.001f )
				fail.Add( $"row {r} not symmetric around centerY: up={up} dn={dn}" );
		}

		// Zero / below-threshold level yields zero radius
		if ( VoiceVisualizerDotLayout.DotRadius( 0f, 0, 6, pitch ) != 0f )
			fail.Add( "level=0 should yield radius 0" );

		// High level yields full interior dots and smaller tapered outer tip dot
		var r0 = VoiceVisualizerDotLayout.DotRadius( 0.85f, 0, 6, pitch );
		var r1 = VoiceVisualizerDotLayout.DotRadius( 0.85f, 1, 6, pitch );
		var r4 = VoiceVisualizerDotLayout.DotRadius( 0.85f, 4, 6, pitch );
		var r5 = VoiceVisualizerDotLayout.DotRadius( 0.85f, 5, 6, pitch );
		if ( r0 <= 0f || MathF.Abs( r0 - r1 ) > 0.001f ) fail.Add( "inner dots at high level should share full radius" );
		if ( r5 >= r0 ) fail.Add( $"outermost tip dot should taper smaller than inner dot (r5={r5}, r0={r0})" );
		if ( r4 <= 0f ) fail.Add( "row 4 should be active at level 0.85" );

		// Monotonic non-increasing radius moving outward from centerline
		var prev = VoiceVisualizerDotLayout.DotRadius( 0.65f, 0, 6, pitch );
		for ( var r = 1; r < 6; r++ )
		{
			var cur = VoiceVisualizerDotLayout.DotRadius( 0.65f, r, 6, pitch );
			if ( cur > prev + 0.0001f ) fail.Add( $"radius increased outward at row {r}: {cur} > {prev}" );
			prev = cur;
		}

		return fail;
	}
}
