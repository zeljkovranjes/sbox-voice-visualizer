/// <summary>Engine-free tests for <see cref="VoiceVisualizerGlowLod"/>: fixed levels, frame-rate steps and hysteresis.</summary>
public static class VoiceVisualizerGlowLodTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();
		var lod = new VoiceVisualizerGlowLod();

		if ( lod.Level( VoiceVisualizerConfig.GlowAuto ) != VoiceVisualizerGlowLod.High ) fail.Add( "auto should start at high" );
		if ( lod.Level( VoiceVisualizerConfig.GlowOff ) != VoiceVisualizerGlowLod.Off ) fail.Add( "off should always be off" );
		if ( lod.Level( VoiceVisualizerConfig.GlowLow ) != VoiceVisualizerGlowLod.Low ) fail.Add( "low should always be low" );

		// A smooth 144 fps keeps full bloom
		for ( var i = 0; i < 300; i++ ) lod.Observe( 1f / 144f );
		if ( lod.AutoLevel != VoiceVisualizerGlowLod.High ) fail.Add( "144 fps should keep high" );

		// 40 fps drops to the saturation lift alone, not further
		for ( var i = 0; i < 300; i++ ) lod.Observe( 1f / 40f );
		if ( lod.AutoLevel != VoiceVisualizerGlowLod.Low ) fail.Add( $"40 fps should settle on low, got {lod.AutoLevel}" );

		// 24 fps turns the pass off; a fixed high setting still wins
		for ( var i = 0; i < 300; i++ ) lod.Observe( 1f / 24f );
		if ( lod.AutoLevel != VoiceVisualizerGlowLod.Off ) fail.Add( $"24 fps should turn the glow off, got {lod.AutoLevel}" );
		if ( lod.Level( VoiceVisualizerConfig.GlowHigh ) != VoiceVisualizerGlowLod.High ) fail.Add( "high should override the auto level" );

		// Hysteresis: 36 fps is between the off and low thresholds, so off holds
		for ( var i = 0; i < 300; i++ ) lod.Observe( 1f / 36f );
		if ( lod.AutoLevel != VoiceVisualizerGlowLod.Off ) fail.Add( "36 fps should not climb back from off" );

		// Recovery climbs one step at a time back to high
		for ( var i = 0; i < 300; i++ ) lod.Observe( 1f / 120f );
		if ( lod.AutoLevel != VoiceVisualizerGlowLod.High ) fail.Add( $"120 fps should climb back to high, got {lod.AutoLevel}" );

		// Pauses and hitches over half a second are ignored
		lod.Observe( 2f );
		if ( lod.AutoLevel != VoiceVisualizerGlowLod.High ) fail.Add( "a 2 s pause should not change the level" );

		return fail;
	}
}
