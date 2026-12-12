/// <summary>Engine-free tests for <see cref="VoiceVisualizerWaveform"/> real-time scrolling halftone waveform, band-isolated EQ bars, phonetic visemes, laughter, peak-hold, and demo signal.</summary>
public static class VoiceVisualizerWaveformTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();
		var wf = new VoiceVisualizerWaveform();
		var demo = new VoiceVisualizerDemoSignal();

		// Silence stays quiet in both modes
		for ( var i = 0; i < 10; i++ ) wf.Update( 0f, null, 0f, 1f, 0f, 1.4f, 0.033f, 28, false, true, true, true, true );
		if ( wf.PeakLevel != 0f ) fail.Add( $"silence produced non-zero PeakLevel {wf.PeakLevel} (wave)" );

		for ( var i = 0; i < 10; i++ ) wf.Update( 0f, null, 0f, 1f, 0f, 1.4f, 0.033f, 28, true, true, true, true, true );
		if ( wf.PeakLevel != 0f ) fail.Add( $"silence produced non-zero PeakLevel {wf.PeakLevel} (bars)" );

		// Demo signal drives expressive bounded column levels in scrolling halftone wave mode
		var t = 0f;
		for ( var i = 0; i < 45; i++ )
		{
			t += 0.033f;
			var amp = demo.Sample( t );
			wf.Update( amp, demo.Visemes, demo.LaughterScore, 1f, demo.StereoPan, 1.4f, 0.033f, 28, false, true, true, true, true );
		}

		if ( wf.PeakLevel <= 0.25f ) fail.Add( $"expected lively demo peak > 0.25, got {wf.PeakLevel}" );
		for ( var c = 0; c < wf.Columns; c++ )
		{
			var v = wf.ColumnLevel( c );
			if ( v < 0f || v > 1f ) fail.Add( $"column {c} out of [0,1]: {v}" );
		}

		// True scrolling halftone wave: short speech burst followed by silence travels right while column 0 returns to 0
		var wfPulse = new VoiceVisualizerWaveform();
		for ( var i = 0; i < 6; i++ ) wfPulse.Update( 0.7f, null, 0f, 1f, 0f, 1.4f, 0.020f, 28, false, true, false, false, false );
		for ( var i = 0; i < 16; i++ ) wfPulse.Update( 0f, null, 0f, 1f, 0f, 1.4f, 0.020f, 28, false, true, false, false, false );
		if ( wfPulse.ColumnLevel( 0 ) > 0.08f )
			fail.Add( $"scrolling wave column 0 should settle near 0 after burst ends, got {wfPulse.ColumnLevel( 0 )}" );
		var midPeak = 0f;
		for ( var c = 8; c <= 16; c++ )
		{
			if ( wfPulse.ColumnLevel( c ) > midPeak ) midPeak = wfPulse.ColumnLevel( c );
		}
		if ( midPeak <= 0.35f )
			fail.Add( $"scrolling wave burst should travel into mid columns (>0.35), got {midPeak}" );

		// True scrolling halftone wave: steady constant tone produces flat non-oscillating plateau (no fake sine ripple)
		var wfSteady = new VoiceVisualizerWaveform();
		for ( var i = 0; i < 80; i++ ) wfSteady.Update( 0.5f, null, 0f, 1f, 0f, 1.4f, 0.020f, 28, false, true, false, false, false );
		var minSteady = 1f;
		var maxSteady = 0f;
		for ( var c = 2; c <= 12; c++ )
		{
			var v = wfSteady.ColumnLevel( c );
			if ( v < minSteady ) minSteady = v;
			if ( v > maxSteady ) maxSteady = v;
		}
		if ( maxSteady - minSteady > 0.16f )
			fail.Add( $"steady constant tone should not ripple on fake sine waves (spread={maxSteady - minSteady})" );

		// Peak hold stays steady during PeakHoldDuration (0.14s) after a fresh spike, then decays cleanly
		var wfPeak = new VoiceVisualizerWaveform();
		for ( var i = 0; i < 16; i++ ) wfPeak.Update( 0.8f, null, 0f, 1f, 0f, 1.4f, 0.016f, 28, false, true, true, false, true );
		var peakBefore = wfPeak.ColumnPeak( 2 );
		if ( peakBefore <= 0.35f ) fail.Add( $"expected spike peak > 0.35, got {peakBefore}" );
		wfPeak.Update( 0f, null, 0f, 1f, 0f, 1.4f, 0.05f, 28, false, true, true, false, true );
		if ( wfPeak.ColumnPeak( 2 ) < wfPeak.ColumnLevel( 2 ) )
			fail.Add( "peak-hold should stay at or above falling column level" );
		if ( wfPeak.ColumnPeak( 2 ) < peakBefore - 0.001f )
			fail.Add( $"peak-hold should hold steady during initial hold duration (before={peakBefore}, after={wfPeak.ColumnPeak( 2 )})" );
		for ( var i = 0; i < 15; i++ ) wfPeak.Update( 0f, null, 0f, 1f, 0f, 1.4f, 0.04f, 28, false, true, true, false, true );
		if ( wfPeak.ColumnPeak( 2 ) >= peakBefore )
			fail.Add( "peak-hold should decay after hold duration expires" );

		// Band-isolated EQ mode (bars): pure low vowel 'ou' (index 14) spikes left bars while right bars stay low
		var eqVowel = new VoiceVisualizerWaveform();
		var ouVisemes = new float[15];
		ouVisemes[14] = 0.9f;
		for ( var i = 0; i < 15; i++ ) eqVowel.Update( 0.6f, ouVisemes, 0f, 1f, 0f, 1.4f, 0.016f, 28, true, true, true, false, true );
		if ( eqVowel.ColumnLevel( 0 ) <= 0.55f )
			fail.Add( $"EQ mode 'ou' should spike left column > 0.55, got {eqVowel.ColumnLevel( 0 )}" );
		if ( eqVowel.ColumnLevel( 27 ) >= 0.08f )
			fail.Add( $"EQ mode 'ou' should keep far-right column < 0.08, got {eqVowel.ColumnLevel( 27 )}" );

		// Band-isolated EQ mode (bars): pure sibilant 'SS' (index 7) spikes far-right bars while left bars stay low
		var eqSib = new VoiceVisualizerWaveform();
		var ssVisemes = new float[15];
		ssVisemes[7] = 0.9f;
		for ( var i = 0; i < 15; i++ ) eqSib.Update( 0.6f, ssVisemes, 0f, 1f, 0f, 1.4f, 0.016f, 28, true, true, true, false, true );
		if ( eqSib.ColumnLevel( 27 ) <= 0.55f )
			fail.Add( $"EQ mode 'SS' should spike far-right column > 0.55, got {eqSib.ColumnLevel( 27 )}" );
		if ( eqSib.ColumnLevel( 0 ) >= 0.08f )
			fail.Add( $"EQ mode 'SS' should keep far-left column < 0.08, got {eqSib.ColumnLevel( 0 )}" );

		// Band-isolated EQ mode (bars): mid vowel 'E' (index 11) peaks in center higher than both ends
		var eqMid = new VoiceVisualizerWaveform();
		var eVisemes = new float[15];
		eVisemes[11] = 0.9f;
		for ( var i = 0; i < 15; i++ ) eqMid.Update( 0.6f, eVisemes, 0f, 1f, 0f, 1.4f, 0.016f, 28, true, true, true, false, true );
		if ( eqMid.ColumnLevel( 12 ) <= 0.50f || eqMid.ColumnLevel( 0 ) >= 0.08f || eqMid.ColumnLevel( 27 ) >= 0.08f )
			fail.Add( $"EQ mode 'E' should isolate mid band (left={eqMid.ColumnLevel( 0 )}, mid={eqMid.ColumnLevel( 12 )}, right={eqMid.ColumnLevel( 27 )})" );

		// Both views run every update: the loudness history moves while the spectrum is primary
		if ( eqMid.WaveLevel( 3 ) <= 0.2f ) fail.Add( $"waveform view should track loudness in spectrum mode, got {eqMid.WaveLevel( 3 )}" );
		if ( eqMid.BandAt( 12f / 27f ) <= 0.5f ) fail.Add( $"BandAt should interpolate the live spectrum, got {eqMid.BandAt( 12f / 27f )}" );

		// No lipsync data: the spectrum stays empty instead of inventing bands from loudness
		var noLipsync = new VoiceVisualizerWaveform();
		for ( var i = 0; i < 15; i++ ) noLipsync.Update( 0.7f, null, 0f, 1f, 0f, 1.4f, 0.016f, 28, true, true, true, false, true );
		if ( noLipsync.PeakLevel != 0f ) fail.Add( $"spectrum without visemes should stay at 0, got {noLipsync.PeakLevel}" );
		if ( noLipsync.WaveLevel( 2 ) <= 0.2f ) fail.Add( "loudness history should still move without visemes" );

		// Phonetic formant helper: vowel aa maps left, sibilant SS maps right
		var vowelVisemes = new float[15];
		vowelVisemes[10] = 1f;
		if ( VoiceVisualizerWaveform.SamplePhoneticFormant( 0.31f, vowelVisemes, 15 ) <= VoiceVisualizerWaveform.SamplePhoneticFormant( 1.0f, vowelVisemes, 15 ) )
			fail.Add( "phonetic vowel aa should map higher on left-mid than far right" );

		var sibVisemes = new float[15];
		sibVisemes[7] = 1f;
		if ( VoiceVisualizerWaveform.SamplePhoneticFormant( 1.0f, sibVisemes, 15 ) <= VoiceVisualizerWaveform.SamplePhoneticFormant( 0.0f, sibVisemes, 15 ) )
			fail.Add( "phonetic sibilant SS should map higher on right than left" );

		// Laughter shimmer tracks laughterScore when enabled
		var wfLaugh = new VoiceVisualizerWaveform();
		for ( var i = 0; i < 15; i++ ) wfLaugh.Update( 0.4f, null, 0.9f, 1f, 0f, 1.4f, 0.033f, 28, true, true, true, true, true );
		if ( wfLaugh.LaughterIntensity <= 0.4f ) fail.Add( $"expected LaughterIntensity > 0.4, got {wfLaugh.LaughterIntensity}" );

		// Reset clears state
		wf.Reset();
		if ( wf.PeakLevel != 0f || wf.SmoothedAmplitude != 0f || wf.LaughterIntensity != 0f )
			fail.Add( "Reset should zero PeakLevel, SmoothedAmplitude, and LaughterIntensity" );

		return fail;
	}
}
