/// <summary>
/// Lipsync-shaped weights for a playing sound, worked out from its own samples: the engine runs lipsync only on voice
/// chat, so for a recorded clip this takes the 512 samples at the playback position, measures 14 Hann-windowed
/// frequency bands (Goertzel, 120 Hz to 7 kHz, log spaced) and lays them into the 15 viseme slots the visualizer reads,
/// low bands in the vowel slots and high ones in the fricatives, with silence in slot 0.
/// </summary>
public sealed class VoiceVisualizerClipAnalyzer
{
	const int Window = 512;
	const int Bands = 14;
	const float LowHz = 120f;
	const float HighHz = 7000f;

	// Viseme slot of each band, lowest band first: ou, oh, aa, RR, E, ih, nn, PP, DD, kk, TH, FF, CH, SS
	static readonly int[] Slots = new int[] { 14, 13, 10, 9, 11, 12, 8, 1, 4, 5, 3, 2, 6, 7 };

	float[] _weights = new float[15];
	float[] _hann = new float[Window];
	float[] _energy = new float[Bands];
	short[] _samples;
	SoundFile _file;
	int _rate;

	public VoiceVisualizerClipAnalyzer()
	{
		for ( var i = 0; i < Window; i++ ) _hann[i] = 0.5f - 0.5f * MathF.Cos( 2f * MathF.PI * i / (Window - 1) );
	}

	/// <summary>The 15 weights for <paramref name="sound"/> now, or null while its samples load or nothing plays.</summary>
	public float[] Measure( SoundHandle sound )
	{
		if ( sound is null || !sound.IsValid() || sound.IsStopped || sound.SoundFile is null ) return null;
		_rate = sound.SampleRate;
		if ( _rate <= 0 || !Ready( sound.SoundFile ) ) return null;

		var start = (int)(sound.Time * _rate) - Window / 2;
		if ( start < 0 ) start = 0;
		if ( start + Window > _samples.Length ) return null;

		var loudness = 0f;
		for ( var b = 0; b < Bands; b++ )
		{
			var hz = LowHz * MathF.Pow( HighHz / LowHz, b / (float)(Bands - 1) );
			var coefficient = 2f * MathF.Cos( 2f * MathF.PI * hz / _rate );
			var s1 = 0f;
			var s2 = 0f;
			for ( var i = 0; i < Window; i++ )
			{
				var s = _samples[start + i] / 32768f * _hann[i] + coefficient * s1 - s2;
				s2 = s1;
				s1 = s;
			}

			var power = s1 * s1 + s2 * s2 - coefficient * s1 * s2;
			// Voices fall off with frequency: lift the high bands so consonants show
			_energy[b] = MathF.Sqrt( MathF.Max( 0f, power ) ) * (1f + b * 0.35f);
			loudness += _energy[b];
		}

		var voiced = Math.Clamp( loudness / 24f, 0f, 1f );
		_weights[0] = 1f - voiced;
		for ( var b = 0; b < Bands; b++ ) _weights[Slots[b]] = loudness > 0f ? _energy[b] / loudness * voiced : 0f;
		return _weights;
	}

	// The clip's samples (mono or downmixed), asked for once per file
	bool Ready( SoundFile file )
	{
		if ( file != _file )
		{
			_file = file;
			_samples = null;
			Load( file );
		}

		return _samples is not null;
	}

	async System.Threading.Tasks.Task Load( SoundFile file )
	{
		var samples = await file.GetSamplesAsync();
		if ( file == _file ) _samples = samples;
	}
}
