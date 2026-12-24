/// <summary>
/// Deterministic speech-like amplitude, realistic 15-viseme syllable phoneme, laughter, and stereo pan generator for
/// testing the visualizer via <c>/voicevis_demo</c> without needing an active microphone.
/// </summary>
public sealed class VoiceVisualizerDemoSignal
{
	public const int VisemeCount = 15;
	// The loudest syllable of a normal voice, as the engine measures it
	const float SpeechPeak = 0.3f;
	float[] _visemes = new float[VisemeCount];

	public IReadOnlyList<float> Visemes => _visemes;
	public float LaughterScore { get; private set; }
	public float StereoPan { get; private set; }

	/// <summary>Evaluates a lively speech-like envelope and discrete syllable phonemes at <paramref name="timeSeconds"/>.</summary>
	public float Sample( float timeSeconds )
	{
		var phrase = 0.5f + 0.5f * MathF.Sin( timeSeconds * 1.35f );
		var syllable = 0.5f + 0.5f * MathF.Sin( timeSeconds * 6.8f + MathF.Sin( timeSeconds * 2.1f ) * 1.4f );
		var accent = 0.5f + 0.5f * MathF.Cos( timeSeconds * 11.3f );

		// Brief natural pauses between spoken phrases, and clear valleys between syllables
		var gate = phrase < 0.14f ? 0f : (phrase - 0.14f) / 0.86f;
		var amplitude = gate * (0.04f + 0.96f * syllable * syllable * (0.55f + 0.45f * accent));
		if ( amplitude < 0f ) amplitude = 0f;
		if ( amplitude > 1f ) amplitude = 1f;

		// Occasional synthetic laughter burst (~20% of cycle)
		var laughCycle = 0.5f + 0.5f * MathF.Sin( timeSeconds * 0.9f - 0.8f );
		LaughterScore = laughCycle > 0.82f ? ((laughCycle - 0.82f) / 0.18f) * amplitude : 0f;

		// Gentle stereo pan sweep so directional cues can be observed in demo mode
		StereoPan = MathF.Sin( timeSeconds * 0.75f ) * 0.75f;

		for ( var i = 0; i < VisemeCount; i++ ) _visemes[i] = 0f;
		_visemes[0] = 1f - amplitude; // viseme_sil
		if ( amplitude <= 0.01f ) return 0f;

		// Step through distinct spoken phonemes (vowels, stops, sibilants) so individual EQ bands jump realistically
		var stepFloat = timeSeconds * 4.6f;
		var step = (int)MathF.Floor( stepFloat );
		var frac = stepFloat - step;
		var primaryIdx = DemoPhoneme( step );
		var nextIdx = DemoPhoneme( step + 1 );
		var secondaryIdx = DemoPhoneme( step + 5 );

		// Lipsync says which sound it is, only a little of how loud
		var strength = 0.5f + 0.5f * amplitude;

		// Smooth crossfade near syllable boundary
		var nextBlend = frac > 0.72f ? (frac - 0.72f) / 0.28f : 0f;
		var primaryWeight = strength * (0.78f * (1f - nextBlend));
		var nextWeight = strength * (0.78f * nextBlend);
		var secondaryWeight = strength * (0.32f * (0.5f + 0.5f * MathF.Sin( timeSeconds * 9.2f )));

		AddWeight( primaryIdx, primaryWeight );
		AddWeight( nextIdx, nextWeight );
		AddWeight( secondaryIdx, secondaryWeight );

		return amplitude * SpeechPeak;
	}

	void AddWeight( int idx, float amount )
	{
		if ( idx <= 0 || idx >= VisemeCount || amount <= 0f ) return;
		var v = _visemes[idx] + amount;
		_visemes[idx] = v > 1f ? 1f : v;
	}

	static int DemoPhoneme( int step )
	{
		var m = step % 12;
		if ( m < 0 ) m += 12;
		switch ( m )
		{
			case 0: return 10; // aa
			case 1: return 7;  // SS
			case 2: return 14; // ou
			case 3: return 4;  // DD
			case 4: return 11; // E
			case 5: return 6;  // CH
			case 6: return 13; // oh
			case 7: return 5;  // kk
			case 8: return 12; // ih
			case 9: return 2;  // FF
			case 10: return 1; // PP
			default: return 9; // RR
		}
	}
}
