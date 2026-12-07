/// <summary>
/// Deterministic speech-like amplitude, 15-viseme, laughter, and stereo pan generator for testing the visualizer look
/// via <c>/voicevis_demo</c> without needing an active microphone.
/// </summary>
public sealed class VoiceVisualizerDemoSignal
{
	public const int VisemeCount = 15;
	float[] _visemes = new float[VisemeCount];

	public IReadOnlyList<float> Visemes => _visemes;
	public float LaughterScore { get; private set; }
	public float StereoPan { get; private set; }

	/// <summary>Evaluates a lively speech-like envelope at <paramref name="timeSeconds"/> in [0, 1].</summary>
	public float Sample( float timeSeconds )
	{
		var phrase = 0.5f + 0.5f * MathF.Sin( timeSeconds * 1.35f );
		var syllable = 0.5f + 0.5f * MathF.Sin( timeSeconds * 6.8f + MathF.Sin( timeSeconds * 2.1f ) * 1.4f );
		var accent = 0.5f + 0.5f * MathF.Cos( timeSeconds * 11.3f );

		// Brief natural pauses between spoken phrases
		var gate = phrase < 0.14f ? 0f : (phrase - 0.14f) / 0.86f;
		var amplitude = gate * (0.22f + 0.58f * syllable + 0.20f * accent);
		if ( amplitude < 0f ) amplitude = 0f;
		if ( amplitude > 1f ) amplitude = 1f;

		// Occasional synthetic laughter burst (~20% of cycle)
		var laughCycle = 0.5f + 0.5f * MathF.Sin( timeSeconds * 0.9f - 0.8f );
		LaughterScore = laughCycle > 0.82f ? ((laughCycle - 0.82f) / 0.18f) * amplitude : 0f;

		// Gentle stereo pan sweep so directional cues can be observed in demo mode
		StereoPan = MathF.Sin( timeSeconds * 0.75f ) * 0.75f;

		// Synthetic moving vowel/consonant formants across the 15 visemes
		var centerA = (0.5f + 0.5f * MathF.Sin( timeSeconds * 2.7f )) * (VisemeCount - 1);
		var centerB = (0.5f + 0.5f * MathF.Cos( timeSeconds * 4.1f + 1.1f )) * (VisemeCount - 1);
		for ( var i = 0; i < VisemeCount; i++ )
		{
			var dA = i - centerA;
			var dB = i - centerB;
			var peakA = MathF.Exp( -(dA * dA) * 0.22f );
			var peakB = MathF.Exp( -(dB * dB) * 0.18f );
			var value = amplitude * (peakA * 0.7f + peakB * 0.5f);
			if ( value > 1f ) value = 1f;
			_visemes[i] = value;
		}

		return amplitude;
	}
}
