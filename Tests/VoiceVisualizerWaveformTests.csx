/// <summary>Engine-free tests for <see cref="VoiceVisualizerWaveform"/> phonetic visemes, laughter, spatial pan, peak-hold, and demo signal.</summary>
public static class VoiceVisualizerWaveformTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();
		var wf = new VoiceVisualizerWaveform();
		var demo = new VoiceVisualizerDemoSignal();

		// Silence stays quiet
		for ( var i = 0; i < 10; i++ ) wf.Update( 0f, null, 0f, 1f, 0f, 1.4f, 0.033f, 28, true, true, true, true );
		if ( wf.PeakLevel != 0f ) fail.Add( $"silence produced non-zero PeakLevel {wf.PeakLevel}" );

		// Demo signal drives expressive bounded column levels
		var t = 0f;
		for ( var i = 0; i < 45; i++ )
		{
			t += 0.033f;
			var amp = demo.Sample( t );
			wf.Update( amp, demo.Visemes, demo.LaughterScore, 1f, demo.StereoPan, 1.4f, 0.033f, 28, true, true, true, true );
		}
		if ( wf.PeakLevel <= 0.25f ) fail.Add( $"expected lively demo peak > 0.25, got {wf.PeakLevel}" );
		for ( var c = 0; c < wf.Columns; c++ )
		{
			var v = wf.ColumnLevel( c );
			if ( v < 0f || v > 1f ) fail.Add( $"column {c} out of [0,1]: {v}" );
		}

		// Peak hold stays above falling level immediately after loudness drops
		var peakBefore = wf.ColumnPeak( 4 );
		wf.Update( 0f, null, 0f, 1f, 0f, 1.4f, 0.05f, 28, true, true, true, true );
		if ( wf.ColumnPeak( 4 ) < wf.ColumnLevel( 4 ) )
			fail.Add( "peak-hold should stay at or above falling column level" );
		if ( peakBefore > 0.1f && wf.ColumnPeak( 4 ) < peakBefore * 0.9f )
			fail.Add( "peak-hold should hold steady during initial hold duration" );

		// Phonetic viseme mapping: open vowel (index 10 = aa) energizes left side more than right side
		var vowelVisemes = new float[15];
		vowelVisemes[10] = 1f;
		var leftVowel = VoiceVisualizerWaveform.SamplePhoneticFormant( 0.0f, vowelVisemes, 15 );
		var rightVowel = VoiceVisualizerWaveform.SamplePhoneticFormant( 1.0f, vowelVisemes, 15 );
		if ( leftVowel <= rightVowel ) fail.Add( "phonetic vowel aa should map higher on left than right" );

		// Sibilant (index 7 = SS) energizes right side more than left side
		var sibVisemes = new float[15];
		sibVisemes[7] = 1f;
		var leftSib = VoiceVisualizerWaveform.SamplePhoneticFormant( 0.0f, sibVisemes, 15 );
		var rightSib = VoiceVisualizerWaveform.SamplePhoneticFormant( 1.0f, sibVisemes, 15 );
		if ( rightSib <= leftSib ) fail.Add( "phonetic sibilant SS should map higher on right than left" );

		// Laughter shimmer tracks laughterScore when enabled
		var wfLaugh = new VoiceVisualizerWaveform();
		for ( var i = 0; i < 15; i++ ) wfLaugh.Update( 0.4f, null, 0.9f, 1f, 0f, 1.4f, 0.033f, 28, true, true, true, true );
		if ( wfLaugh.LaughterIntensity <= 0.4f ) fail.Add( $"expected LaughterIntensity > 0.4, got {wfLaugh.LaughterIntensity}" );

		// Reset clears state
		wf.Reset();
		if ( wf.PeakLevel != 0f || wf.SmoothedAmplitude != 0f || wf.LaughterIntensity != 0f )
			fail.Add( "Reset should zero PeakLevel, SmoothedAmplitude, and LaughterIntensity" );

		return fail;
	}
}
