/// <summary>Engine-free tests for <see cref="VoiceVisualizerBarLayout"/> bottom-aligned spectrum bar geometry.</summary>
public static class VoiceVisualizerBarLayoutTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();
		var pad = 2.5f;
		var pitch = VoiceVisualizerBarLayout.ComputePitch( 440, 38, pad );
		var barW = VoiceVisualizerBarLayout.BarWidth( pitch );
		if ( pitch <= 0f || barW <= 0f || barW >= pitch )
			fail.Add( $"invalid bar pitch/width: pitch={pitch} barW={barW}" );

		// First and last bars stay inside horizontal padding
		var firstX = VoiceVisualizerBarLayout.ColumnLeftX( 440, 38, pitch, 0, barW );
		var lastX = VoiceVisualizerBarLayout.ColumnLeftX( 440, 38, pitch, 37, barW );
		if ( firstX < pad - 0.1f ) fail.Add( $"first bar left {firstX} exceeds padding {pad}" );
		if ( lastX + barW > 440f - pad + 0.1f ) fail.Add( $"last bar right {lastX + barW} exceeds canvas width" );

		// Bottom sits flush at canvas height
		var bottomY = VoiceVisualizerBarLayout.BottomY( 76 );
		if ( MathF.Abs( bottomY - 76f ) > 0.001f ) fail.Add( $"expected bottomY=76, got {bottomY}" );

		// Below-threshold yields 0; full level rises cleanly from bottom up to top padding
		if ( VoiceVisualizerBarLayout.BarHeight( 0f, 76, pad ) != 0f )
			fail.Add( "zero level should produce 0 bar height" );

		var maxH = VoiceVisualizerBarLayout.BarHeight( 1f, 76, pad );
		if ( MathF.Abs( (bottomY - maxH) - pad ) > 0.1f )
			fail.Add( $"max bar top {bottomY - maxH} should align with top padding {pad}" );

		var midH = VoiceVisualizerBarLayout.BarHeight( 0.5f, 76, pad );
		if ( midH <= 0f || midH >= maxH )
			fail.Add( $"mid-level bar height {midH} should sit strictly between 0 and {maxH}" );

		return fail;
	}
}
