/// <summary>Engine-free tests for <see cref="VoiceVisualizerWaveform"/>: the moving wave, the lipsync bands and coming to rest.</summary>
public static class VoiceVisualizerWaveformTests
{
	const float Step = 1f / 60f;

	static void Feed( VoiceVisualizerWaveform voice, int count, float amplitude, float[] visemes, int columns, bool spectrum )
	{
		for ( var i = 0; i < count; i++ ) voice.Update( amplitude, visemes, 0f, 1f, 0f, VoiceVisualizerConfig.DefaultSensitivity, Step, columns, spectrum, true );
	}

	static float[] Only( int slot )
	{
		var visemes = new float[15];
		visemes[slot] = 0.9f;
		return visemes;
	}

	public static List<string> Run()
	{
		var fail = new List<string>();

		foreach ( var spectrum in new[] { false, true } )
		{
			var quiet = new VoiceVisualizerWaveform();
			Feed( quiet, 60, 0f, null, 28, spectrum );
			if ( quiet.PeakLevel != 0f || !quiet.IsSilent ) fail.Add( $"silence should stay silent (spectrum {spectrum})" );

			// Everything a voice drew is gone soon after it stops, so nothing is left on the card
			Feed( quiet, 90, 0.3f, Only( 10 ), 28, spectrum );
			if ( quiet.IsSilent || quiet.PeakLevel < 0.4f ) fail.Add( $"speech should show (spectrum {spectrum}), got {quiet.PeakLevel}" );
			Feed( quiet, 120, 0f, null, 28, spectrum );
			if ( !quiet.IsSilent || quiet.PeakLevel != 0f ) fail.Add( $"two seconds after speech nothing should be left (spectrum {spectrum}), peak {quiet.PeakLevel}" );
			for ( var i = 0; i < 28; i++ )
			{
				if ( quiet.Levels[i] != 0f || quiet.Crests[i] != 0f ) fail.Add( $"column {i} should be empty (spectrum {spectrum})" );
			}
		}

		// A short burst travels to the older columns while the newest returns to nothing
		var burst = new VoiceVisualizerWaveform();
		Feed( burst, 8, 0.4f, null, 28, false );
		Feed( burst, 28, 0f, null, 28, false );
		if ( burst.Levels[0] > 0.05f ) fail.Add( $"the newest column should be quiet again, got {burst.Levels[0]}" );
		var travelled = 0f;
		for ( var i = 9; i < 20; i++ ) travelled = MathF.Max( travelled, burst.Levels[i] );
		if ( travelled < 0.3f ) fail.Add( $"the burst should have moved on, got {travelled}" );

		// It moves a little every redraw, never from nothing to full
		var before = new float[28];
		var largest = 0f;
		var talking = new VoiceVisualizerWaveform();
		var demo = new VoiceVisualizerDemoSignal();
		for ( var i = 0; i < 240; i++ )
		{
			talking.Update( demo.Sample( i * Step ) * 0.3f, null, 0f, 1f, 0f, 1.4f, Step, 28, false, true );
			for ( var c = 0; c < 28; c++ )
			{
				var value = talking.Levels[c];
				if ( value < 0f || value > 1f || talking.Crests[c] < value - 0.001f ) fail.Add( $"column {c} out of order: {value}, crest {talking.Crests[c]}" );
				if ( i > 0 && c > 1 ) largest = MathF.Max( largest, MathF.Abs( value - before[c] ) );
				before[c] = value;
			}
		}
		if ( largest > 0.5f ) fail.Add( $"a column jumped by {largest} in one redraw" );

		// Each sound raises its own bars and leaves the others low: vowels left, hisses right. Lipsync weights of real
		// speech are often around a third
		foreach ( var weight in new[] { 0.3f, 0.9f } )
		{
			foreach ( var slot in new[] { 14, 10, 11, 5, 7 } )
			{
				var visemes = new float[15];
				visemes[slot] = weight;
				var one = new VoiceVisualizerWaveform();
				Feed( one, 40, 0.3f, visemes, 28, true );
				var place = VoiceVisualizerWaveform.AcousticBand( slot ) * 27 / 13;
				var far = place > 13 ? one.Levels[1] : one.Levels[26];
				if ( one.Levels[place] < 0.4f || one.Levels[place] < far * 3f ) fail.Add( $"sound {slot} at {weight}: its bars {one.Levels[place]}, the far ones {far}" );
			}
		}

		// Without lipsync the loudness takes over
		var plain = new VoiceVisualizerWaveform();
		Feed( plain, 60, 0.3f, null, 28, true );
		if ( plain.Levels[2] < 0.45f ) fail.Add( $"a voice without lipsync should still move the bars, got {plain.Levels[2]}" );

		// Every column count a canvas can ask for
		foreach ( var columns in new[] { 2, 12, 46, VoiceVisualizerWaveform.MaxColumns, 400 } )
		{
			var any = new VoiceVisualizerWaveform();
			Feed( any, 40, 0.3f, Only( 10 ), columns, true );
			if ( any.Columns > VoiceVisualizerWaveform.MaxColumns || any.PeakLevel <= 0f ) fail.Add( $"{columns} columns gave {any.Columns}, peak {any.PeakLevel}" );
		}

		// A long pause between redraws and a zero step do no harm
		var odd = new VoiceVisualizerWaveform();
		odd.Update( 0.3f, null, 0f, 1f, 0f, 1.4f, 3f, 28, false, true );
		odd.Update( float.NaN, null, float.NaN, 1f, 0f, 1.4f, 0f, 28, false, true );
		odd.Update( float.NaN, null, 0f, 1f, 0f, 1.4f, Step, 28, false, true );
		if ( float.IsNaN( odd.PeakLevel ) || float.IsNaN( odd.Loudness ) ) fail.Add( "a broken amplitude should not spread" );

		var laugh = new VoiceVisualizerWaveform();
		for ( var i = 0; i < 40; i++ ) laugh.Update( 0.2f, null, 0.9f, 1f, 0f, 1.4f, Step, 28, false, true );
		if ( laugh.Laughter < 0.6f ) fail.Add( $"laughter should show, got {laugh.Laughter}" );
		laugh.Reset();
		if ( laugh.Laughter != 0f || laugh.PeakLevel != 0f || !laugh.IsSilent ) fail.Add( "Reset should clear everything" );
		return fail;
	}
}
