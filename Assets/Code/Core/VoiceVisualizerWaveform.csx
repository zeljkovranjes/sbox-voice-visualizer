/// <summary>
/// Real-time vocal processor for one speaker supporting two authentic physical modes:
/// <list type="bullet">
/// <item><b>Halftone waveform mode</b> (<c>spectrumMode = false</c>): fractionally interpolated rolling speech
/// envelope modulated by 14-band acoustic viseme formants for a silky time-domain voice wave.</item>
/// <item><b>Spectrum bar EQ mode</b> (<c>spectrumMode = true</c>): band-isolated 14-band acoustic analyzer driven
/// directly by live OVR <c>Voice.Visemes</c> (vowels on the left, stops in the middle, fricatives/sibilants on the
/// right) with fast attack, crisp decay, and near-zero floor on inactive bands so specific bars spike independently
/// with what the speaker actually says.</item>
/// </list>
/// Allocates no memory during updates.
/// </summary>
public sealed class VoiceVisualizerWaveform
{
	public const int MaxColumns = VoiceVisualizerConfig.MaxColumns;
	const int MaxVisemes = 16;
	const int AcousticBandCount = 14;
	const float HistoryStepSeconds = 0.032f;
	const float WaveAttackRate = 30f;
	const float WaveReleaseRate = 10f;
	const float BarsAttackRate = 42f;
	const float BarsReleaseRate = 12.5f;
	const float PeakHoldDuration = 0.14f;
	const float PeakFallRate = 1.65f;
	const float SilenceFloor = 0.003f;

	float[] _levels = new float[MaxColumns];
	float[] _peaks = new float[MaxColumns];
	float[] _peakHold = new float[MaxColumns];
	float[] _targets = new float[MaxColumns];
	float[] _history = new float[MaxColumns];
	float[] _visemeBuf = new float[MaxVisemes];
	float[] _bands = new float[AcousticBandCount];
	float _sampleAccum;
	float _phase;
	float _prevEnergy;
	float _flux;
	float _smoothedAmplitude;
	float _peakLevel;
	float _laughterIntensity;
	int _columns = VoiceVisualizerConfig.DefaultColumns;

	public int Columns => _columns;
	public float SmoothedAmplitude => _smoothedAmplitude;
	public float PeakLevel => _peakLevel;
	public float LaughterIntensity => _laughterIntensity;

	public void Reset()
	{
		for ( var i = 0; i < MaxColumns; i++ )
		{
			_levels[i] = 0f;
			_peaks[i] = 0f;
			_peakHold[i] = 0f;
			_targets[i] = 0f;
			_history[i] = 0f;
		}

		for ( var i = 0; i < MaxVisemes; i++ ) _visemeBuf[i] = 0f;
		for ( var i = 0; i < AcousticBandCount; i++ ) _bands[i] = 0f;

		_sampleAccum = 0f;
		_phase = 0f;
		_prevEnergy = 0f;
		_flux = 0f;
		_smoothedAmplitude = 0f;
		_peakLevel = 0f;
		_laughterIntensity = 0f;
	}

	public float ColumnLevel( int index )
	{
		if ( index < 0 || index >= _columns ) return 0f;
		return _levels[index];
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
		var fluxBlend = 1f - MathF.Exp( -(instantFlux > _flux ? 32f : 12f) * dt );
		_flux = _flux + (instantFlux - _flux) * fluxBlend;

		var ampBlend = 1f - MathF.Exp( -(energy > _smoothedAmplitude ? WaveAttackRate : WaveReleaseRate) * dt );
		_smoothedAmplitude = _smoothedAmplitude + (energy - _smoothedAmplitude) * ampBlend;
		if ( _smoothedAmplitude < 0.001f ) _smoothedAmplitude = 0f;

		_phase += dt * (4.5f + _smoothedAmplitude * 6.0f + _laughterIntensity * 4.5f);
		if ( _phase > 628.3185f ) _phase -= 628.3185f;

		// Keep rolling speech history advancing smoothly for halftone waveform mode
		_sampleAccum += dt;
		while ( _sampleAccum >= HistoryStepSeconds )
		{
			_sampleAccum -= HistoryStepSeconds;
			for ( var i = _columns - 1; i > 0; i-- )
			{
				_history[i] = _history[i - 1] * 0.965f;
			}

			_history[0] = energy;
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
		var visemeTotal = PopulateAcousticBands( _bands, _visemeBuf, visemeCount, phoneticVisemes );
		var hasVisemes = visemeCount >= 15 && visemeTotal > 0.02f;
		var visemeMix = ClampRange( (visemeTotal - 0.02f) / 0.12f, 0f, 1f );
		var denom = _columns > 1 ? (float)(_columns - 1) : 1f;
		var historyFrac = ClampRange( _sampleAccum / HistoryStepSeconds, 0f, 1f );

		if ( spectrumMode )
		{
			ComputeSpectrumBarTargets( energy, visemeMix, denom, spatialAudio, stereoPan );
		}
		else
		{
			ComputeHalftoneWaveTargets( energy, historyFrac, hasVisemes, denom, spatialAudio, stereoPan );
		}

		// Smooth each column with style-appropriate attack/release and optional peak-hold inertia
		var peak = 0f;
		var attackRate = spectrumMode ? BarsAttackRate : WaveAttackRate;
		var releaseRate = spectrumMode ? BarsReleaseRate : WaveReleaseRate;
		var attackFactor = 1f - MathF.Exp( -attackRate * dt );
		var releaseFactor = 1f - MathF.Exp( -releaseRate * dt );

		for ( var i = 0; i < _columns; i++ )
		{
			var current = _levels[i];
			var target = _targets[i];
			var next = current + (target - current) * (target > current ? attackFactor : releaseFactor);
			if ( next < 0.001f ) next = 0f;
			if ( next > 1f ) next = 1f;
			_levels[i] = next;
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

	/// <summary>
	/// Band-isolated EQ targets for <c>bars</c> style: each column responds directly to the 14 live OVR speech viseme
	/// bands via a narrow acoustic kernel so active phonemes spike individual bars while inactive bands stay low.
	/// Falls back gracefully to loudness + transient flux only when lipsync data is absent.
	/// </summary>
	void ComputeSpectrumBarTargets( float energy, float visemeMix, float denom, bool spatialAudio, float stereoPan )
	{
		if ( _smoothedAmplitude <= 0.002f && energy <= 0.002f )
		{
			for ( var i = 0; i < _columns; i++ ) _targets[i] = 0f;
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
			var visemeTarget = shapedBand * loudScale;

			// 2. Fallback when LipSync is disabled or warming up on the first frame: speech-body + consonant-transient lobes
			var fallbackTarget = 0f;
			if ( visemeMix < 0.999f )
			{
				var bodyLobe = MathF.Exp( -((u - 0.28f) * (u - 0.28f)) * 18f ) * _smoothedAmplitude * 0.85f;
				var midLobe = MathF.Exp( -((u - 0.56f) * (u - 0.56f)) * 22f ) * (0.45f * _smoothedAmplitude + 0.55f * _flux);
				var hiLobe = MathF.Exp( -((u - 0.82f) * (u - 0.82f)) * 26f ) * _flux * 0.95f;
				fallbackTarget = ClampRange( bodyLobe + midLobe + hiLobe, 0f, 1f );
			}

			var target = (visemeTarget * visemeMix + fallbackTarget * (1f - visemeMix)) * stereoScale;

			// Laughter shimmer: bright high-frequency flutter when laughter score rises
			if ( _laughterIntensity > 0.02f )
			{
				var sparkle = 0.5f + 0.5f * MathF.Sin( i * 1.9f - _phase * 3.4f );
				var hiWeight = 0.35f + 0.65f * u;
				target += _laughterIntensity * (0.10f + 0.28f * sparkle) * loudness * hiWeight;
			}

			if ( target < 0.002f ) target = 0f;
			if ( target > 1f ) target = 1f;
			_targets[i] = target;
		}
	}

	/// <summary>
	/// Silky time-domain speech wave targets for <c>halftone</c> style: fractionally interpolated rolling loudness
	/// history combined with 14-band phonetic formant peaks.
	/// </summary>
	void ComputeHalftoneWaveTargets( float energy, float historyFrac, bool hasVisemes, float denom, bool spatialAudio, float stereoPan )
	{
		for ( var i = 0; i < _columns; i++ )
		{
			var u = i / denom;
			var newer = i == 0 ? energy : _history[i - 1];
			var hist = _history[i] + (newer - _history[i]) * historyFrac;

			var waveA = 0.5f + 0.5f * MathF.Sin( u * 11.4f - _phase * 1.15f );
			var waveB = 0.5f + 0.5f * MathF.Cos( u * 19.2f + _phase * 0.72f );
			var harmonic = 0.34f + 0.44f * waveA + 0.22f * waveB;
			var profile = 1.0f - 0.24f * u * u;

			var stereoScale = spatialAudio ? VoiceVisualizerSpatialMath.StereoPanWeight( stereoPan, u ) : 1f;
			var baseSignal = hist * 0.62f + _smoothedAmplitude * 0.38f;
			var shaped = baseSignal * harmonic * profile * stereoScale;

			if ( hasVisemes && _smoothedAmplitude > 0.01f )
			{
				var formant = SampleAcousticKernel( u, _bands, AcousticBandCount );
				var boostedFormant = formant <= 0.005f ? 0f : MathF.Pow( ClampRange( formant * 1.45f, 0f, 1f ), 0.82f );
				shaped = shaped * 0.62f + (boostedFormant * _smoothedAmplitude * stereoScale) * 0.68f;
			}

			if ( _laughterIntensity > 0.02f && _smoothedAmplitude > 0.01f )
			{
				var sparkle = 0.5f + 0.5f * MathF.Sin( u * 29.0f - _phase * 3.1f );
				shaped += _laughterIntensity * (0.14f + 0.24f * sparkle) * _smoothedAmplitude;
			}

			if ( shaped < 0.002f ) shaped = 0f;
			if ( shaped > 1f ) shaped = 1f;
			_targets[i] = shaped;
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
