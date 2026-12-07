/// <summary>Engine-free tests for <see cref="VoiceVisualizerWaveform"/> and <see cref="VoiceVisualizerDemoSignal"/>.</summary>
public static class VoiceVisualizerWaveformTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();
		var wf = new VoiceVisualizerWaveform();

		// Silence stays at zero
		for ( var i = 0; i < 20; i++ ) wf.Update( 0f, null, 1.4f, 0.033f, 32 );
		if ( wf.PeakLevel > 0.001f ) fail.Add( "silence should keep PeakLevel at 0" );

		// Active speech raises levels and populates multiple columns
		var demo = new VoiceVisualizerDemoSignal();
		for ( var step = 0; step < 60; step++ )
		{
			var t = step * 0.033f;
			var amp = demo.Sample( t );
			wf.Update( amp, demo.Visemes, 1.4f, 0.033f, 32 );
		}

		var nonZero = 0;
		for ( var c = 0; c < 32; c++ )
		{
			var v = wf.ColumnLevel( c );
			if ( v < 0f || v > 1f ) fail.Add( $"column {c} out of [0,1]: {v}" );
			if ( v > 0.05f ) nonZero++;
		}

		if ( nonZero < 12 ) fail.Add( $"expected active speech across >=12 columns, got {nonZero}" );

		// Sustained silence decays cleanly back to near zero
		for ( var step = 0; step < 120; step++ ) wf.Update( 0f, null, 1.4f, 0.033f, 32 );
		if ( wf.PeakLevel > 0.02f ) fail.Add( $"silence should decay PeakLevel < 0.02, got {wf.PeakLevel}" );

		// Reset zeroes everything immediately
		wf.Update( 0.8f, null, 1.4f, 0.033f, 32 );
		wf.Reset();
		if ( wf.PeakLevel != 0f || wf.SmoothedAmplitude != 0f ) fail.Add( "Reset should zero PeakLevel and SmoothedAmplitude" );

		return fail;
	}
}
