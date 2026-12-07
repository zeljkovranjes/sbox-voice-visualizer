/// <summary>Engine-free tests for <see cref="VoiceVisualizerSpatialMath"/> proximity, stereo pan, fade, and world-bar math.</summary>
public static class VoiceVisualizerSpatialMathTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();

		// Distance attenuation monotonic and bounded
		var near = VoiceVisualizerSpatialMath.DistanceAttenuation( 50f, 1800f );
		var mid = VoiceVisualizerSpatialMath.DistanceAttenuation( 900f, 1800f );
		var far = VoiceVisualizerSpatialMath.DistanceAttenuation( 2400f, 1800f );
		if ( near <= mid || mid <= far ) fail.Add( $"distance attenuation not monotonic: {near}, {mid}, {far}" );
		if ( far < VoiceVisualizerSpatialMath.MinDistanceGain - 0.001f ) fail.Add( "far attenuation dropped below MinDistanceGain" );

		// Stereo pan tilts right columns higher when pan > 0, left columns higher when pan < 0
		var rightPanLeftCol = VoiceVisualizerSpatialMath.StereoPanWeight( 1f, 0f );
		var rightPanRightCol = VoiceVisualizerSpatialMath.StereoPanWeight( 1f, 1f );
		if ( rightPanRightCol <= rightPanLeftCol ) fail.Add( "pan=+1 should weight right column above left column" );
		var leftPanLeftCol = VoiceVisualizerSpatialMath.StereoPanWeight( -1f, 0f );
		var leftPanRightCol = VoiceVisualizerSpatialMath.StereoPanWeight( -1f, 1f );
		if ( leftPanLeftCol <= leftPanRightCol ) fail.Add( "pan=-1 should weight left column above right column" );

		// Tail fade alpha holds at 1 while recording and decays smoothly at tail of HoldSeconds
		if ( VoiceVisualizerSpatialMath.ComputeFadeAlpha( 1.5f, 0.35f, true ) != 1f )
			fail.Add( "recording local player should keep fade alpha 1" );
		if ( VoiceVisualizerSpatialMath.ComputeFadeAlpha( 0.05f, 0.35f, false ) != 1f )
			fail.Add( "early hold window should stay at fade alpha 1" );
		var tailMid = VoiceVisualizerSpatialMath.ComputeFadeAlpha( 0.28f, 0.35f, false );
		if ( tailMid <= 0f || tailMid >= 1f ) fail.Add( $"expected partial fade near end of hold, got {tailMid}" );
		if ( VoiceVisualizerSpatialMath.ComputeFadeAlpha( 0.40f, 0.35f, false ) != 0f )
			fail.Add( "past HoldSeconds should yield fade alpha 0" );

		// World bar scale and alpha decrease cleanly with distance
		if ( VoiceVisualizerSpatialMath.WorldBarScale( 100f, 1800f ) <= VoiceVisualizerSpatialMath.WorldBarScale( 1500f, 1800f ) )
			fail.Add( "WorldBarScale should shrink with distance" );
		if ( VoiceVisualizerSpatialMath.WorldBarAlpha( 200f, 1800f ) != 1f )
			fail.Add( "nearby world bar should be full alpha" );
		if ( VoiceVisualizerSpatialMath.WorldBarAlpha( 1850f, 1800f ) != 0f )
			fail.Add( "out-of-range world bar should be alpha 0" );

		return fail;
	}
}
