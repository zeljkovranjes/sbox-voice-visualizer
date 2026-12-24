/// <summary>Engine-free tests for <see cref="VoiceVisualizerLoudness"/>: noise, quiet and loud voices, and smooth motion.</summary>
public static class VoiceVisualizerLoudnessTests
{
	const float Step = 1f / 60f;

	// Speech as amplitudes: syllables 4 a second between a tenth of the peak and the peak, a pause every 2 seconds
	static float Speech( float t, float peak )
	{
		if ( t % 2f > 1.6f ) return peak * 0.01f;
		var s = 0.5f + 0.5f * MathF.Sin( t * 25f );
		return peak * (0.1f + 0.9f * s * s);
	}

	static float Decibels( float db ) => MathF.Pow( 10f, db / 20f );

	public static List<string> Run()
	{
		var fail = new List<string>();

		var silent = new VoiceVisualizerLoudness();
		for ( var i = 0; i < 120; i++ ) silent.Update( 0f, 1f, Step );
		if ( silent.Level != 0f || silent.Crest != 0f || silent.Swing != 0f ) fail.Add( "silence should give nothing" );

		// A fan or hiss at -46 dB, never a word: shown at most for the moment it takes to learn it
		var noise = new VoiceVisualizerLoudness();
		var seen = 0f;
		for ( var i = 0; i < 600; i++ )
		{
			noise.Update( Decibels( -46f + 2f * MathF.Sin( i * 1.7f ) ), 1f, Step );
			if ( i > 30 ) seen = MathF.Max( seen, noise.Level );
		}
		if ( seen > 0.02f ) fail.Add( $"steady background noise should draw nothing, got {seen}" );

		// A whisper still fills a good part, a shout more, and both keep their syllables apart
		var levels = new List<float>();
		foreach ( var db in new[] { -36f, -22f, -8f } )
		{
			var voice = new VoiceVisualizerLoudness();
			var high = 0f;
			var low = 1f;
			for ( var i = 0; i < 480; i++ )
			{
				var t = i * Step;
				voice.Update( Speech( t, Decibels( db ) ), 1f, Step );
				if ( t < 4f || t % 2f > 1.4f || t % 2f < 0.2f ) continue;
				high = MathF.Max( high, voice.Level );
				low = MathF.Min( low, voice.Level );
			}

			levels.Add( high );
			if ( high - low < 0.25f ) fail.Add( $"syllables at {db} dB should stand apart, got {low} to {high}" );
			var rest = voice.Level;
			for ( var i = 0; i < 60; i++ ) voice.Update( 0f, 1f, Step );
			if ( voice.Level != 0f ) fail.Add( $"a second after the last word the level should be 0, got {voice.Level} from {rest}" );
		}
		if ( levels[0] < 0.4f ) fail.Add( $"a quiet voice should be clearly visible, got {levels[0]}" );
		if ( !(levels[0] < levels[1] && levels[1] < levels[2]) ) fail.Add( $"louder voices should draw larger: {levels[0]}, {levels[1]}, {levels[2]}" );
		if ( levels[2] > 1f ) fail.Add( $"a shout must stay within 1, got {levels[2]}" );

		// One held note doesn't fade as if it were noise
		var note = new VoiceVisualizerLoudness();
		for ( var i = 0; i < 480; i++ ) note.Update( Decibels( -18f ), 1f, Step );
		if ( note.Level < 0.5f ) fail.Add( $"a held note should stay visible, got {note.Level}" );

		// No jumps: at 60 a second one step moves at most the attack's share, and the fall is gentle
		var moving = new VoiceVisualizerLoudness();
		var before = 0f;
		for ( var i = 0; i < 240; i++ )
		{
			moving.Update( Speech( i * Step, 0.2f ), 1f, Step );
			if ( before - moving.Level > 0.2f ) fail.Add( $"the level fell from {before} to {moving.Level} in one step" );
			if ( moving.Crest < moving.Level ) fail.Add( "the crest must not be below the level" );
			before = moving.Level;
		}

		// The same second of speech at 30 and 120 steps ends up alike
		var slow = new VoiceVisualizerLoudness();
		var fast = new VoiceVisualizerLoudness();
		for ( var i = 0; i < 30; i++ ) slow.Update( 0.1f, 1f, 1f / 30f );
		for ( var i = 0; i < 120; i++ ) fast.Update( 0.1f, 1f, 1f / 120f );
		if ( MathF.Abs( slow.Level - fast.Level ) > 0.05f ) fail.Add( $"the frame rate should not matter: {slow.Level} and {fast.Level}" );

		// Sensitivity
		var plain = new VoiceVisualizerLoudness();
		var boosted = new VoiceVisualizerLoudness();
		for ( var i = 0; i < 20; i++ )
		{
			plain.Update( 0.02f, 1f, Step );
			boosted.Update( 0.02f, 2.5f, Step );
		}
		if ( boosted.Level <= plain.Level ) fail.Add( "more sensitivity should draw larger" );
		return fail;
	}
}
