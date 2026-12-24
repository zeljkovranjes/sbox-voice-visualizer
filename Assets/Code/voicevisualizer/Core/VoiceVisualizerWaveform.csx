/// <summary>
/// One speaker's voice as columns to draw, from live data only. Two views:
/// <list type="bullet">
/// <item><b>Wave</b>: the last second of loudness, newest sound in column 0, moving a fraction of a column every
/// redraw. Its crests are the peaks of the same moments, so they travel with the wave.</item>
/// <item><b>Bands</b>: the 14 live lipsync bands, vowels left and sibilants right, so each sound raises its own columns;
/// the others keep a trace of the wave. A voice the engine has no lipsync for shows the wave instead.</item>
/// </list>
/// <see cref="Levels"/> and <see cref="Crests"/> are the view the style draws. Update it once per redraw; it allocates
/// nothing. Engine-free.
/// </summary>
public sealed class VoiceVisualizerWaveform
{
	public const int MaxColumns = 96;

	/// <summary>Levels under this draw nothing.</summary>
	public const float Visible = 0.02f;
	public const float WindowSeconds = 1.05f;

	const int BandCount = 14;
	const int Samples = 64;
	const float StepSeconds = 1f / 48f;
	const float BedShare = 0.12f;
	const float BandAttackSeconds = 0.022f;
	const float BandReleaseSeconds = 0.09f;
	const float CrestFallPerSecond = 1.5f;

	VoiceVisualizerLoudness _loudness = new VoiceVisualizerLoudness();

	// The last seconds of the voice in fixed steps, a ring: _head is the newest
	float[] _levelRing = new float[Samples];
	float[] _crestRing = new float[Samples];
	float[] _swingRing = new float[Samples];
	int _head;
	float _sinceStep;
	float _quiet = 100f;

	float[] _wave = new float[MaxColumns];
	float[] _waveCrest = new float[MaxColumns];
	float[] _bands = new float[MaxColumns];
	float[] _bandCrest = new float[MaxColumns];
	float[] _targets = new float[MaxColumns];

	// Per column: its size by age and direction, and each band's reach into it, worked out when the layout changes
	float[] _shape = new float[MaxColumns];
	float[] _reach = new float[MaxColumns * BandCount];
	int _shapeColumns;
	float _shapePan;
	int _reachColumns;
	bool _bandsLive;
	bool _hadBands;
	float _lipsync;
	bool _spectrum;

	public int Columns { get; private set; } = VoiceVisualizerConfig.DefaultColumns;

	/// <summary>The drawn view's columns.</summary>
	public float[] Levels => _spectrum ? _bands : _wave;

	/// <summary>The recent peaks of the drawn view, never below <see cref="Levels"/>.</summary>
	public float[] Crests => _spectrum ? _bandCrest : _waveCrest;

	/// <summary>The loudness wave, also while a style draws the bands.</summary>
	public float[] Wave => _wave;

	/// <summary>The lipsync bands. Only kept up while a style draws them.</summary>
	public float[] Bands => _bands;

	/// <summary>The highest level drawn now.</summary>
	public float PeakLevel { get; private set; }

	/// <summary>How loud the speaker is now.</summary>
	public float Loudness => _loudness.Level;
	public float LoudnessCrest => _loudness.Crest;

	/// <summary>0 to 1 while they laugh.</summary>
	public float Laughter { get; private set; }

	/// <summary>Loudness added up over time: grows while they talk and holds in silence.</summary>
	public float Travel { get; private set; }

	/// <summary>Nothing to draw: the last sound has left the window and nothing is fading.</summary>
	public bool IsSilent => _quiet > WindowSeconds + 0.1f && !_bandsLive;

	public void Reset()
	{
		_loudness.Reset();
		for ( var i = 0; i < Samples; i++ )
		{
			_levelRing[i] = 0f;
			_crestRing[i] = 0f;
			_swingRing[i] = 0f;
		}

		for ( var i = 0; i < MaxColumns; i++ )
		{
			_wave[i] = 0f;
			_waveCrest[i] = 0f;
			_bands[i] = 0f;
			_bandCrest[i] = 0f;
		}

		_sinceStep = 0f;
		_quiet = 100f;
		_bandsLive = false;
		_hadBands = false;
		_lipsync = 0f;
		PeakLevel = 0f;
		Laughter = 0f;
		Travel = 0f;
	}

	/// <summary>
	/// Moves the voice on by <paramref name="dt"/> seconds. <paramref name="visemes"/> are the engine's 15 lipsync
	/// weights, or null; <paramref name="size"/> scales the drawing (a distant voice), <paramref name="pan"/> leans it to
	/// the side it comes from. <paramref name="spectrum"/> draws the bands.
	/// </summary>
	public void Update( float amplitude, IReadOnlyList<float> visemes, float laughter, float size, float pan, float sensitivity,
		float dt, int columns, bool spectrum, bool phonetic )
	{
		if ( !(dt > 0f) ) return;
		if ( dt > 0.1f ) dt = 0.1f;

		_loudness.Update( amplitude > 0f ? amplitude : 0f, sensitivity / VoiceVisualizerConfig.DefaultSensitivity, dt );
		var level = _loudness.Level;
		_quiet = _loudness.Crest > 0f ? 0f : _quiet + dt;
		Travel += level * dt;
		if ( Travel > 10000f ) Travel -= 10000f;
		Laughter += ((laughter > 0f ? MathF.Min( laughter, 1f ) : 0f) - Laughter) * (1f - MathF.Exp( -14f * dt ));
		if ( Laughter < 0.01f ) Laughter = 0f;

		_sinceStep += dt;
		while ( _sinceStep >= StepSeconds )
		{
			_sinceStep -= StepSeconds;
			_head = (_head + 1) & (Samples - 1);
			_levelRing[_head] = level;
			_crestRing[_head] = _loudness.Crest;
			_swingRing[_head] = _loudness.Swing;
		}

		if ( columns > MaxColumns ) columns = MaxColumns;
		if ( columns < 2 ) columns = 2;
		if ( columns != Columns || spectrum != _spectrum )
		{
			Columns = columns;
			_spectrum = spectrum;
			_bandsLive = spectrum;
		}

		FillWave( size, pan );
		if ( spectrum ) FillBands( visemes, dt, phonetic );
	}

	/// <summary>The voice's swing around its own average <paramref name="seconds"/> ago, -1 to 1.</summary>
	public float SwingAt( float seconds )
	{
		var back = (seconds - _sinceStep) / StepSeconds;
		if ( back <= 0f ) return _loudness.Swing;
		var whole = (int)back;
		if ( whole >= Samples - 2 ) return 0f;
		var newer = _swingRing[(_head - whole) & (Samples - 1)];
		return newer + (_swingRing[(_head - whole - 1) & (Samples - 1)] - newer) * (back - whole);
	}

	// Each column shows the voice as it was that long ago, between the two nearest steps
	void FillWave( float size, float pan )
	{
		var columns = Columns;
		var wave = _wave;
		var crests = _waveCrest;
		if ( _quiet > WindowSeconds + 0.1f )
		{
			if ( PeakLevel == 0f && wave[columns - 1] == 0f ) return;
			for ( var i = 0; i < MaxColumns; i++ )
			{
				wave[i] = 0f;
				crests[i] = 0f;
			}

			PeakLevel = 0f;
			return;
		}

		EnsureShape( pan );
		var levels = _levelRing;
		var tops = _crestRing;
		var shape = _shape;
		var head = _head;
		var spacing = WindowSeconds / (columns - 1) / StepSeconds;
		var back = -_sinceStep / StepSeconds;
		var peak = 0f;
		for ( var i = 0; i < columns; i++ )
		{
			var scale = shape[i] * size;
			if ( back <= 0f )
			{
				// Newer than the last step: from now to it
				var f = i == 0 ? 1f : -back * StepSeconds / _sinceStep;
				wave[i] = (levels[head] + (_loudness.Level - levels[head]) * f) * scale;
				crests[i] = (tops[head] + (_loudness.Crest - tops[head]) * f) * scale;
			}
			else
			{
				var whole = (int)back;
				var a = (head - whole) & 63;
				var b = (a - 1) & 63;
				var f = back - whole;
				wave[i] = (levels[a] + (levels[b] - levels[a]) * f) * scale;
				crests[i] = (tops[a] + (tops[b] - tops[a]) * f) * scale;
			}

			if ( crests[i] > peak ) peak = crests[i];
			back += spacing;
		}

		if ( !_spectrum ) PeakLevel = peak;
	}

	void EnsureShape( float pan )
	{
		var lean = MathF.Round( pan * 10f ) * 0.1f;
		if ( _shapeColumns == Columns && _shapePan == lean ) return;
		_shapeColumns = Columns;
		_shapePan = lean;
		for ( var i = 0; i < Columns; i++ )
		{
			var u = i / (float)(Columns - 1);
			// Older sound tapers off
			_shape[i] = MathF.Min( 1f, (1f - 0.38f * u * u) * VoiceVisualizerSpatialMath.StereoPanWeight( lean, u ) );
		}
	}

	void FillBands( IReadOnlyList<float> visemes, float dt, bool phonetic )
	{
		var columns = Columns;
		var targets = _targets;
		for ( var i = 0; i < columns; i++ ) targets[i] = 0f;

		var loud = _loudness.Level;
		var total = 0f;
		if ( loud > 0f && visemes is not null )
		{
			EnsureReach();
			var slot = -1;
			foreach ( var weight in visemes )
			{
				// Slot 0 is silence
				slot++;
				if ( slot == 0 || slot > BandCount || !(weight > 0.01f) ) continue;
				total += weight;
				var band = phonetic ? AcousticBand( slot ) : slot - 1;
				var row = band * MaxColumns;
				var center = band * (columns - 1) / (BandCount - 1);
				var spread = columns * 5 / (BandCount * 2) + 1;
				var last = Math.Min( columns - 1, center + spread );
				for ( var i = Math.Max( 0, center - spread ); i <= last; i++ )
				{
					var value = weight * _reach[row + i];
					var before = targets[i];
					targets[i] = value > before ? value + before * 0.18f : before + value * 0.18f;
				}
			}
		}

		// Whether the engine gives this voice lipsync at all: without it the bed takes over
		_lipsync += ((total > 0.05f ? 1f : 0f) - _lipsync) * (1f - MathF.Exp( -dt / (total > 0.05f ? 0.05f : 0.35f) ));
		var bed = BedShare + (1f - BedShare) * (1f - _lipsync);
		var attack = 1f - MathF.Exp( -dt / BandAttackSeconds );
		var release = 1f - MathF.Exp( -dt / BandReleaseSeconds );
		var fall = CrestFallPerSecond * dt;
		var bands = _bands;
		var crests = _bandCrest;
		var wave = _wave;
		var lift = 0.2f + 0.8f * loud;
		var peak = 0f;
		for ( var i = 0; i < columns; i++ )
		{
			var target = targets[i];
			if ( target > 0f ) target = MathF.Min( 1f, MathF.Sqrt( target * 1.35f ) * lift );
			var under = wave[i] * bed;
			if ( under > target ) target = under;

			var level = bands[i];
			level += (target - level) * (target > level ? attack : release);
			if ( level < 0.004f ) level = 0f;
			bands[i] = level;

			var crest = crests[i] - fall;
			if ( crest < level ) crest = level;
			crests[i] = crest;
			if ( crest > peak ) peak = crest;
		}

		PeakLevel = peak;
		_bandsLive = peak > 0f;
	}

	// How far each band reaches into each column: a bell around the band's place
	void EnsureReach()
	{
		if ( _reachColumns == Columns ) return;
		_reachColumns = Columns;
		for ( var b = 0; b < BandCount; b++ )
		{
			for ( var i = 0; i < Columns; i++ )
			{
				var d = i / (float)(Columns - 1) * (BandCount - 1) - b;
				_reach[b * MaxColumns + i] = MathF.Exp( -d * d * 0.95f );
			}
		}
	}

	/// <summary>
	/// The band, lowest pitch first, of a lipsync slot 1 to 14: ou, oh, PP, nn, aa, RR, E, ih, kk, DD, CH, FF, TH, SS.
	/// </summary>
	public static int AcousticBand( int slot )
	{
		if ( slot == 1 ) return 2;
		if ( slot == 2 ) return 11;
		if ( slot == 3 ) return 12;
		if ( slot == 4 ) return 9;
		if ( slot == 5 ) return 8;
		if ( slot == 6 ) return 10;
		if ( slot == 7 ) return 13;
		if ( slot == 8 ) return 3;
		if ( slot == 9 ) return 5;
		if ( slot == 10 ) return 4;
		if ( slot == 11 ) return 6;
		if ( slot == 12 ) return 7;
		if ( slot == 13 ) return 1;
		return 0;
	}
}
