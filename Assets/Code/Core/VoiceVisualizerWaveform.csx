/// <summary>
/// Real-time vocal processor for one speaker. Every update computes both live views of the voice, with no
/// synthetic carrier waves:
/// <list type="bullet">
/// <item><b>Waveform</b> (<see cref="WaveLevel"/>): the scrolling time-domain loudness and onset history, newest sound
/// in column 0, so every syllable travels across the card and pauses carve real valleys.</item>
/// <item><b>Spectrum</b> (<see cref="BandLevel"/>): the 14 live OVR <c>Voice.Visemes</c> bands (vowels left, stops in
/// the middle, sibilants right) with zero floor on inactive bands.</item>
/// </list>
/// <c>spectrumMode</c> picks the primary view, which <see cref="ColumnLevel"/>, <see cref="ColumnPeak"/> and
/// <see cref="PeakLevel"/> follow. Allocates no memory during updates.
/// </summary>
public sealed class VoiceVisualizerWaveform
{
	public const int MaxColumns = VoiceVisualizerConfig.MaxColumns;
	const int MaxVisemes = 16;
	const int AcousticBandCount = 14;
	const float WaveformWindowSeconds = 0.92f;
	const float MinHistoryStepSeconds = 0.016f;
	const float MaxHistoryStepSeconds = 0.045f;
	const float WaveAttackRate = 38f;
	const float WaveReleaseRate = 18f;
	const float BarsAttackRate = 42f;
	const float BarsReleaseRate = 12.5f;
	const float PeakHoldDuration = 0.14f;
	const float PeakFallRate = 1.65f;
	const float SilenceFloor = 0.003f;

	float[] _waveLevels = new float[MaxColumns];
	float[] _bandLevels = new float[MaxColumns];
	float[] _waveTargets = new float[MaxColumns];
	float[] _bandTargets = new float[MaxColumns];
	float[] _peaks = new float[MaxColumns];
	float[] _peakHold = new float[MaxColumns];
	float[] _history = new float[MaxColumns];
	float[] _visemeBuf = new float[MaxVisemes];
	float[] _bands = new float[AcousticBandCount];
	float _sampleAccum;
	float _prevEnergy;
	float _flux;
	float _smoothedAmplitude;
	float _peakLevel;
	float _laughterIntensity;
	float _travel;
	int _columns = VoiceVisualizerConfig.DefaultColumns;
	bool _spectrumPrimary;

	public int Columns => _columns;
	public float SmoothedAmplitude => _smoothedAmplitude;
	public float PeakLevel => _peakLevel;
	public float LaughterIntensity => _laughterIntensity;

	/// <summary>Loudness integrated over time (loudness × seconds): grows while the speaker talks, holds in silence.</summary>
	public float VoiceTravel => _travel;

	public void Reset()
	{
		for ( var i = 0; i < MaxColumns; i++ )
		{
			_waveLevels[i] = 0f;
			_bandLevels[i] = 0f;
			_waveTargets[i] = 0f;
			_bandTargets[i] = 0f;
			_peaks[i] = 0f;
			_peakHold[i] = 0f;
			_history[i] = 0f;
		}

		for ( var i = 0; i < MaxVisemes; i++ ) _visemeBuf[i] = 0f;
		for ( var i = 0; i < AcousticBandCount; i++ ) _bands[i] = 0f;

		_sampleAccum = 0f;
		_prevEnergy = 0f;
		_flux = 0f;
		_smoothedAmplitude = 0f;
		_peakLevel = 0f;
		_laughterIntensity = 0f;
		_travel = 0f;
	}

	/// <summary>Level of column <paramref name="index"/> in the primary view (spectrum or waveform).</summary>
	public float ColumnLevel( int index )
	{
		if ( index < 0 || index >= _columns ) return 0f;
		return _spectrumPrimary ? _bandLevels[index] : _waveLevels[index];
	}

	/// <summary>Scrolling loudness history at column <paramref name="index"/> (0 = newest).</summary>
	public float WaveLevel( int index )
	{
		if ( index < 0 || index >= _columns ) return 0f;
		return _waveLevels[index];
	}

	/// <summary>Viseme spectrum at column <paramref name="index"/> (0 = lowest band).</summary>
	public float BandLevel( int index )
	{
		if ( index < 0 || index >= _columns ) return 0f;
		return _bandLevels[index];
	}

	/// <summary>Loudness history at fractional position <paramref name="u"/> in [0, 1], linearly interpolated.</summary>
	public float WaveAt( float u ) => Interpolate( _waveLevels, u );

	/// <summary>Viseme spectrum at fractional position <paramref name="u"/> in [0, 1], linearly interpolated.</summary>
	public float BandAt( float u ) => Interpolate( _bandLevels, u );

	float Interpolate( float[] levels, float u )
	{
		if ( _columns <= 1 ) return levels[0];
		var pos = ClampRange( u, 0f, 1f ) * (_columns - 1);
		var i = (int)pos;
		if ( i >= _columns - 1 ) return levels[_columns - 1];
		var f = pos - i;
		return levels[i] + (levels[i + 1] - levels[i]) * f;
	}

	/// <summary>Falling peak-hold level for column <paramref name="index"/>.</summary>
	public float ColumnPeak( int index )
	{
		if ( index < 0 || index >= _columns ) return 0f;
		return _peaks[index];
	}

	/// <summary>
	/// Advances the visualizer state by <paramref name="dt"/> seconds using live voice amplitude, optional 15-band
	/// viseme weights, laughter score, spatial proximity/pan, style mode, and feature toggles.
	/// </summary>
	public void Update(
		float amplitude,
		IReadOnlyList<float> visemes,
		float laughterScore,
		float distanceGain,
		float stereoPan,
		float sensitivity,
		float dt,
		int columns,
		bool spectrumMode,
		bool phoneticVisemes,
		bool laughterShimmer,
		bool spatialAudio,
		bool peakHold )
	{
		if ( dt <= 0f || float.IsNaN( dt ) ) return;
		if ( dt > 0.1f ) dt = 0.1f;

		_columns = VoiceVisualizerConfig.ClampColumns( columns );
		_spectrumPrimary = spectrumMode;
		var gain = sensitivity < VoiceVisualizerConfig.MinSensitivity ? VoiceVisualizerConfig.MinSensitivity : sensitivity;
		var raw = amplitude < 0f || float.IsNaN( amplitude ) ? 0f : amplitude;

		var distScale = spatialAudio ? ClampRange( distanceGain, VoiceVisualizerSpatialMath.MinDistanceGain, 1f ) : 1f;
		var laughInput = laughterShimmer && !float.IsNaN( laughterScore ) ? ClampRange( laughterScore, 0f, 1f ) : 0f;
		var laughBlend = 1f - MathF.Exp( -14f * dt );
		_laughterIntensity = _laughterIntensity + (laughInput - _laughterIntensity) * laughBlend;
		if ( _laughterIntensity < 0.005f ) _laughterIntensity = 0f;

		// Soft-knee loudness compression so both quiet speech and loud shouts fill the visualizer expressively
		var boosted = raw * gain * 3.2f * distScale;
		var energy = boosted <= 0f ? 0f : boosted / (1f + boosted * 0.45f);
		if ( energy < SilenceFloor ) energy = 0f;
		if ( energy > 1f ) energy = 1f;

		// Track short-term loudness transients (syllable onsets / plosives)
		var instantFlux = MathF.Abs( energy - _prevEnergy ) * 3.5f;
		if ( instantFlux > 1f ) instantFlux = 1f;
		_prevEnergy = energy;
		_travel += energy * dt;
		if ( _travel > 10000f ) _travel -= 10000f;
		var fluxBlend = 1f - MathF.Exp( -(instantFlux > _flux ? 32f : 12f) * dt );
		_flux = _flux + (instantFlux - _flux) * fluxBlend;

		var ampBlend = 1f - MathF.Exp( -(energy > _smoothedAmplitude ? WaveAttackRate : WaveReleaseRate) * dt );
		_smoothedAmplitude = _smoothedAmplitude + (energy - _smoothedAmplitude) * ampBlend;
		if ( _smoothedAmplitude < 0.001f ) _smoothedAmplitude = 0f;

		// Real vocal sample entering column 0 of the time-domain scrolling waveform
		var waveSample = energy <= 0f ? 0f : ClampRange( energy + _flux * 0.22f * energy, 0f, 1f );

		// Consistent ~0.92s scrolling window whatever the column count
		var stepSeconds = ClampRange( WaveformWindowSeconds / _columns, MinHistoryStepSeconds, MaxHistoryStepSeconds );
		_sampleAccum += dt;
		while ( _sampleAccum >= stepSeconds )
		{
			_sampleAccum -= stepSeconds;
			for ( var i = _columns - 1; i > 0; i-- )
			{
				_history[i] = _history[i - 1] * 0.985f;
			}

			_history[0] = waveSample;
		}

		// Copy visemes via foreach (avoids Breen IReadOnlyList.Count ambiguity)
		var visemeCount = 0;
		if ( visemes is not null )
		{
			foreach ( var w in visemes )
			{
				if ( visemeCount >= MaxVisemes ) break;
				_visemeBuf[visemeCount] = w < 0f || float.IsNaN( w ) ? 0f : w > 1f ? 1f : w;
				visemeCount++;
			}
		}

		// Build 14 active speech bands (skipping index 0 = viseme_sil) in acoustic low->high or raw order
		PopulateAcousticBands( _bands, _visemeBuf, visemeCount, phoneticVisemes );
		var denom = _columns > 1 ? (float)(_columns - 1) : 1f;
		var historyFrac = ClampRange( _sampleAccum / stepSeconds, 0f, 1f );

		ComputeSpectrumBarTargets( energy, denom, spatialAudio, stereoPan );
		ComputeHalftoneWaveTargets( waveSample, historyFrac, denom, spatialAudio, stereoPan );

		// Smooth each view with its own attack/release; the primary view drives peak-hold inertia
		var peak = 0f;
		var waveAttack = 1f - MathF.Exp( -WaveAttackRate * dt );
		var waveRelease = 1f - MathF.Exp( -WaveReleaseRate * dt );
		var bandAttack = 1f - MathF.Exp( -BarsAttackRate * dt );
		var bandRelease = 1f - MathF.Exp( -BarsReleaseRate * dt );

		for ( var i = 0; i < _columns; i++ )
		{
			var waveNext = Smooth( _waveLevels[i], _waveTargets[i], waveAttack, waveRelease );
			var bandNext = Smooth( _bandLevels[i], _bandTargets[i], bandAttack, bandRelease );
			_waveLevels[i] = waveNext;
			_bandLevels[i] = bandNext;
			var next = spectrumMode ? bandNext : waveNext;
			if ( next > peak ) peak = next;

			if ( peakHold )
			{
				if ( next >= _peaks[i] )
				{
					_peaks[i] = next;
					_peakHold[i] = PeakHoldDuration;
				}
				else if ( _peakHold[i] > 0f )
				{
					_peakHold[i] -= dt;
				}
				else
				{
					var decayed = _peaks[i] - PeakFallRate * dt;
					_peaks[i] = decayed < next ? next : decayed;
					if ( _peaks[i] < 0.002f ) _peaks[i] = 0f;
				}
			}
			else
			{
				_peaks[i] = next;
				_peakHold[i] = 0f;
			}
		}

		_peakLevel = peak;
	}

	static float Smooth( float current, float target, float attack, float release )
	{
		var next = current + (target - current) * (target > current ? attack : release);
		if ( next < 0.001f ) return 0f;
		if ( next > 1f ) return 1f;
		return next;
	}

	/// <summary>
	/// Band-isolated spectrum targets: each column responds directly to the 14 live OVR speech viseme
	/// bands via a narrow acoustic kernel so active phonemes spike individual bars while inactive bands stay at zero.
	/// Without lipsync data the spectrum stays empty: nothing is invented in its place.
	/// </summary>
	void ComputeSpectrumBarTargets( float energy, float denom, bool spatialAudio, float stereoPan )
	{
		if ( _smoothedAmplitude <= 0.002f && energy <= 0.002f )
		{
			for ( var i = 0; i < _columns; i++ ) _bandTargets[i] = 0f;
			return;
		}

		// Live speech loudness envelope with subtle onset punch
		var loudness = ClampRange( MathF.Max( _smoothedAmplitude, energy * 0.92f ) + _flux * 0.14f, 0f, 1f );
		var loudScale = 0.24f + 0.76f * loudness;

		for ( var i = 0; i < _columns; i++ )
		{
			var u = i / denom;
			var stereoScale = spatialAudio ? VoiceVisualizerSpatialMath.StereoPanWeight( stereoPan, u ) : 1f;

			// 1. Primary live phonetic band energy (sharp per-band Gaussian kernel; inactive bands stay near 0)
			var rawBand = SampleAcousticKernel( u, _bands, AcousticBandCount );
			var shapedBand = rawBand <= 0.005f ? 0f : MathF.Pow( ClampRange( rawBand * 1.55f, 0f, 1f ), 0.78f );
			var target = shapedBand * loudScale * stereoScale;

			// Laughter lifts the live bands in proportion to the measured laughter score
			if ( _laughterIntensity > 0.02f ) target += _laughterIntensity * 0.25f * target;

			if ( target < 0.002f ) target = 0f;
			if ( target > 1f ) target = 1f;
			_bandTargets[i] = target;
		}
	}

	/// <summary>
	/// Pure real-time scrolling time-domain waveform targets: each column shows fractionally
	/// interpolated live speech amplitude/transient history with zero synthetic sine waves or global smear.
	/// </summary>
	void ComputeHalftoneWaveTargets( float waveSample, float historyFrac, float denom, bool spatialAudio, float stereoPan )
	{
		for ( var i = 0; i < _columns; i++ )
		{
			var u = i / denom;
			var newer = i == 0 ? waveSample : _history[i - 1];
			var hist = _history[i] + (newer - _history[i]) * historyFrac;

			var stereoScale = spatialAudio ? VoiceVisualizerSpatialMath.StereoPanWeight( stereoPan, u ) : 1f;
			var shaped = hist * stereoScale;

			// Laughter lifts the live history in proportion to the measured laughter score
			if ( _laughterIntensity > 0.02f ) shaped += _laughterIntensity * 0.2f * shaped;

			if ( shaped < 0.002f ) shaped = 0f;
			if ( shaped > 1f ) shaped = 1f;
			_waveTargets[i] = shaped;
		}
	}

	/// <summary>
	/// Maps the 14 active OVR visemes (skipping index 0 = <c>viseme_sil</c>) into low-to-high acoustic frequency order:
	/// <c>ou, oh, PP, nn, aa, RR, E, ih, kk, DD, CH, FF, TH, SS</c>, or raw OVR order <c>1..14</c> when
	/// <paramref name="phoneticOrder"/> is false. Returns the sum of active band weights.
	/// </summary>
	public static float PopulateAcousticBands( float[] bands, float[] visemes, int visemeCount, bool phoneticOrder )
	{
		if ( bands is null || bands.Length < AcousticBandCount ) return 0f;
		if ( visemes is null || visemeCount < 15 )
		{
			for ( var i = 0; i < AcousticBandCount; i++ ) bands[i] = 0f;
			return 0f;
		}

		var total = 0f;
		for ( var b = 0; b < AcousticBandCount; b++ )
		{
			var idx = phoneticOrder ? AcousticVisemeIndex( b ) : (b + 1);
			var v = visemes[idx];
			if ( float.IsNaN( v ) || v < 0f ) v = 0f;
			else if ( v > 1f ) v = 1f;
			bands[b] = v;
			total += v;
		}

		return total;
	}

	/// <summary>
	/// Evaluates the 14-band acoustic formant response at normalized spectrum position <paramref name="u"/> in [0, 1]
	/// from raw OVR 15-viseme weights (low vowels left, sibilants right).
	/// </summary>
	public static float SamplePhoneticFormant( float u, float[] visemes, int count )
	{
		if ( visemes is null || count < 15 ) return 0f;
		var pos = ClampRange( u, 0f, 1f ) * (AcousticBandCount - 1);
		var peak = 0f;
		var overlap = 0f;
		for ( var b = 0; b < AcousticBandCount; b++ )
		{
			var v = visemes[AcousticVisemeIndex( b )];
			if ( v <= 0.002f || float.IsNaN( v ) ) continue;
			var d = pos - b;
			var d2 = d * d;
			if ( d2 > 6.25f ) continue;
			var contrib = v * MathF.Exp( -d2 * 1.25f );
			if ( contrib > peak ) peak = contrib;
			overlap += contrib;
		}

		var combined = peak + (overlap - peak) * 0.18f;
		return ClampRange( combined, 0f, 1f );
	}

	static float SampleAcousticKernel( float u, float[] bands, int bandCount )
	{
		if ( bands is null || bandCount <= 1 ) return 0f;
		var pos = ClampRange( u, 0f, 1f ) * (bandCount - 1);
		var peak = 0f;
		var overlap = 0f;
		for ( var b = 0; b < bandCount; b++ )
		{
			var v = bands[b];
			if ( v <= 0.002f ) continue;
			var d = pos - b;
			var d2 = d * d;
			if ( d2 > 6.25f ) continue;
			var contrib = v * MathF.Exp( -d2 * 1.25f );
			if ( contrib > peak ) peak = contrib;
			overlap += contrib;
		}

		var combined = peak + (overlap - peak) * 0.18f;
		return ClampRange( combined, 0f, 1f );
	}

	static int AcousticVisemeIndex( int band )
	{
		switch ( band )
		{
			case 0: return 14;  // ou (~300-700 Hz)
			case 1: return 13;  // oh (~500-900 Hz)
			case 2: return 1;   // PP (~250-600 Hz bilabial)
			case 3: return 8;   // nn (~300-1000 Hz nasal)
			case 4: return 10;  // aa (~750-1150 Hz open vowel)
			case 5: return 9;   // RR (~1100-1600 Hz rhotic)
			case 6: return 11;  // E  (~1600-2000 Hz front-mid)
			case 7: return 12;  // ih (~2000-2500 Hz bright vowel)
			case 8: return 5;   // kk (~1800-2800 Hz velar stop)
			case 9: return 4;   // DD (~2500-3800 Hz alveolar stop)
			case 10: return 6;  // CH (~3200-5000 Hz sh/ch)
			case 11: return 2;  // FF (~4500-6500 Hz f/v)
			case 12: return 3;  // TH (~5500-7500 Hz th)
			default: return 7;  // SS (~6500-9500 Hz sibilant)
		}
	}

	static float ClampRange( float v, float min, float max )
	{
		if ( float.IsNaN( v ) || v < min ) return min;
		if ( v > max ) return max;
		return v;
	}
}
