/// <summary>
/// Real-time vocal envelope processor for one speaker: combines live voice amplitude history, phonetic viseme formant
/// mapping, laughter shimmer, spatial proximity/stereo weighting, and per-column peak-hold inertia to drive both the
/// halftone dot-matrix and bottom-aligned spectrum bar visualizers. Allocates no memory during updates.
/// </summary>
public sealed class VoiceVisualizerWaveform
{
	public const int MaxColumns = VoiceVisualizerConfig.MaxColumns;
	const int MaxVisemes = 16;
	const float HistoryStepSeconds = 0.036f;
	const float AttackRate = 28f;
	const float ReleaseRate = 9.5f;
	const float PeakHoldDuration = 0.14f;
	const float PeakFallRate = 1.65f;
	const float SilenceFloor = 0.003f;

	float[] _levels = new float[MaxColumns];
	float[] _peaks = new float[MaxColumns];
	float[] _peakHold = new float[MaxColumns];
	float[] _targets = new float[MaxColumns];
	float[] _history = new float[MaxColumns];
	float[] _visemeBuf = new float[MaxVisemes];
	float _sampleAccum;
	float _phase;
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

		_sampleAccum = 0f;
		_phase = 0f;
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
	/// Advances the waveform by <paramref name="dt"/> seconds using live voice amplitude, optional 15-band viseme
	/// weights, laughter score, spatial proximity/pan, and feature toggles.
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

		var ampBlend = 1f - MathF.Exp( -(energy > _smoothedAmplitude ? AttackRate : ReleaseRate) * dt );
		_smoothedAmplitude = _smoothedAmplitude + (energy - _smoothedAmplitude) * ampBlend;
		if ( _smoothedAmplitude < 0.001f ) _smoothedAmplitude = 0f;

		_phase += dt * (4.5f + _smoothedAmplitude * 6.0f + _laughterIntensity * 4.5f);
		if ( _phase > 628.3185f ) _phase -= 628.3185f;

		// Shift rolling speech history from left to right at fixed cadence so bursts travel organically across columns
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

		var hasVisemes = visemeCount > 1;
		var denom = _columns > 1 ? (float)(_columns - 1) : 1f;

		for ( var i = 0; i < _columns; i++ )
		{
			var u = i / denom;
			var hist = _history[i];

			// Multi-lobe speech contour: strong vocal energy on left/mid peaks, natural crisp valleys, delicate high tail
			var waveA = 0.5f + 0.5f * MathF.Sin( u * 11.4f - _phase * 1.15f );
			var waveB = 0.5f + 0.5f * MathF.Cos( u * 19.2f + _phase * 0.72f );
			var harmonic = 0.34f + 0.44f * waveA + 0.22f * waveB;

			// Slight natural roll-off on the far right (matching reference silhouette)
			var profile = 1.0f - 0.26f * u * u;

			var formant = 0f;
			if ( hasVisemes )
			{
				formant = phoneticVisemes
					? SamplePhoneticFormant( u, _visemeBuf, visemeCount )
					: SampleLinearFormant( u, _visemeBuf, visemeCount );
			}

			var stereoScale = spatialAudio ? VoiceVisualizerSpatialMath.StereoPanWeight( stereoPan, u ) : 1f;

			// Combine rolling history with immediate speech energy so peaks react instantly and travel across the strip
			var baseSignal = hist * 0.60f + _smoothedAmplitude * 0.40f;
			var shaped = baseSignal * harmonic * profile * stereoScale;
			if ( hasVisemes && _smoothedAmplitude > 0.01f )
			{
				shaped = shaped * 0.70f + (formant * _smoothedAmplitude * profile * stereoScale) * 0.58f;
			}

			// Laughter shimmer: lively sparkling ripple & peak lift across higher harmonics
			if ( _laughterIntensity > 0.02f && _smoothedAmplitude > 0.01f )
			{
				var sparkle = 0.5f + 0.5f * MathF.Sin( u * 29.0f - _phase * 3.1f );
				shaped += _laughterIntensity * (0.14f + 0.24f * sparkle) * _smoothedAmplitude;
			}

			if ( shaped < 0.002f ) shaped = 0f;
			if ( shaped > 1f ) shaped = 1f;
			_targets[i] = shaped;
		}

		// Smooth each column with fast attack and controlled release, plus optional peak-hold inertia
		var peak = 0f;
		var attackFactor = 1f - MathF.Exp( -AttackRate * dt );
		var releaseFactor = 1f - MathF.Exp( -ReleaseRate * dt );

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
	/// Groups OVR 15-viseme indices phonetically from warm low vowels on the left to crisp sibilants on the right:
	/// [0] open vowels (aa, oh, ou), [1] front vowels (E, ih), [2] voiced/nasal/liquids (PP, nn, RR),
	/// [3] stops/velars (DD, kk), [4] fricatives/sibilants (FF, TH, CH, SS).
	/// </summary>
	public static float SamplePhoneticFormant( float u, float[] visemes, int count )
	{
		if ( visemes is null || count < 15 ) return SampleLinearFormant( u, visemes, count );

		var b0 = MathF.Max( visemes[10], MathF.Max( visemes[13], visemes[14] ) );
		var b1 = MathF.Max( visemes[11], visemes[12] );
		var b2 = MathF.Max( visemes[1], MathF.Max( visemes[8], visemes[9] ) );
		var b3 = MathF.Max( visemes[4], visemes[5] );
		var b4 = MathF.Max( visemes[2], MathF.Max( visemes[3], MathF.Max( visemes[6], visemes[7] ) ) );

		var pos = ClampRange( u, 0f, 1f ) * 4f;
		var seg = (int)pos;
		var f = pos - seg;
		if ( seg <= 0 ) return b0 + (b1 - b0) * f;
		if ( seg == 1 ) return b1 + (b2 - b1) * f;
		if ( seg == 2 ) return b2 + (b3 - b2) * f;
		if ( seg == 3 ) return b3 + (b4 - b3) * f;
		return b4;
	}

	static float SampleLinearFormant( float u, float[] visemes, int count )
	{
		if ( visemes is null || count <= 0 ) return 0f;
		var vPos = ClampRange( u, 0f, 1f ) * (count - 1);
		var v0 = (int)vPos;
		var v1 = v0 + 1 < count ? v0 + 1 : v0;
		var vf = vPos - v0;
		var w0 = visemes[v0];
		var w1 = visemes[v1];
		return w0 + (w1 - w0) * vf;
	}

	static float ClampRange( float v, float min, float max )
	{
		if ( float.IsNaN( v ) || v < min ) return min;
		if ( v > max ) return max;
		return v;
	}
}
