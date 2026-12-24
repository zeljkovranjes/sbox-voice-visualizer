/// <summary>Engine-free tests for <see cref="VoiceVisualizerGlowLod"/>: fixed settings, and auto following the frame rate.</summary>
public static class VoiceVisualizerGlowLodTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();
		var glow = new VoiceVisualizerGlowLod();
		if ( !glow.Shows( VoiceVisualizerConfig.GlowAuto ) ) fail.Add( "auto should start on" );
		Frames( glow, 144f );
		if ( !glow.Shows( VoiceVisualizerConfig.GlowAuto ) ) fail.Add( "144 fps should keep the bloom" );
		Frames( glow, 40f );
		if ( glow.Shows( VoiceVisualizerConfig.GlowAuto ) ) fail.Add( "40 fps should turn it off" );
		if ( !glow.Shows( VoiceVisualizerConfig.GlowOn ) ) fail.Add( "on should win over the frame rate" );
		Frames( glow, 54f );
		if ( glow.Shows( VoiceVisualizerConfig.GlowAuto ) ) fail.Add( "54 fps should not flicker it back on" );
		Frames( glow, 90f );
		if ( !glow.Shows( VoiceVisualizerConfig.GlowAuto ) ) fail.Add( "90 fps should bring it back" );
		if ( glow.Shows( VoiceVisualizerConfig.GlowOff ) ) fail.Add( "off should always be off" );
		glow.Observe( 2f );
		if ( !glow.Shows( VoiceVisualizerConfig.GlowAuto ) ) fail.Add( "one long pause should not count" );
		return fail;
	}

	static void Frames( VoiceVisualizerGlowLod glow, float fps )
	{
		for ( var i = 0; i < 300; i++ ) glow.Observe( 1f / fps );
	}
}
