/// <summary>
/// Deterministic speech-like amplitude and 15-viseme generator for testing the visualizer look via <c>/voicevis_demo</c>
/// without needing an active microphone.
/// </summary>
public sealed class VoiceVisualizerDemoSignal
{
	public const int VisemeCount = 15;

	float[] _visemes = new float[VisemeCount];

	public IReadOnlyList<float> Visemes => _visemes;

	/// <summary>Evaluates a synthetic vocal amplitude in [0, 1] and updates <see cref="Visemes"/> for time <paramref name="t"/>.</summary>
	public float Sample( float t )
	{
		// Layered syllable envelope with realistic breath pauses
		var phrase = 0.5f + 0.5f * MathF.Sin( t * 1.35f );
		var syllable = 0.5f + 0.5f * MathF.Sin( t * 6.8f + MathF.Sin( t * 2.1f ) * 1.4f );
		var accent = 0.5f + 0.5f * MathF.Cos( t * 11.3f );

		var gate = phrase < 0.14f ? 0f : (phrase - 0.14f) / 0.86f;
		var amplitude = gate * (0.22f + 0.58f * syllable + 0.20f * accent);
		if ( amplitude < 0f ) amplitude = 0f;
		if ( amplitude > 1f ) amplitude = 1f;

		// Spread formant peaks across the 15 visemes
		var centerA = (0.5f + 0.5f * MathF.Sin( t * 2.7f )) * (VisemeCount - 1);
		var centerB = (0.5f + 0.5f * MathF.Cos( t * 4.1f + 1.1f )) * (VisemeCount - 1);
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
