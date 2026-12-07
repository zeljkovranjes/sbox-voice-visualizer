/// <summary>
/// Real-time vocal envelope processor for one speaker: combines live voice amplitude history with optional lipsync
/// viseme formant energy and smooth attack/release filtering to drive the mirrored halftone dot-matrix columns.
/// Allocates no memory during updates.
/// </summary>
public sealed class VoiceVisualizerWaveform
{
	public const int MaxColumns = VoiceVisualizerConfig.MaxColumns;
	const int MaxVisemes = 16;
	const float HistoryStepSeconds = 0.036f;
	const float AttackRate = 28f;
	const float ReleaseRate = 9.5f;
	const float SilenceFloor = 0.003f;

	float[] _levels = new float[MaxColumns];
	float[] _targets = new float[MaxColumns];
	float[] _history = new float[MaxColumns];
	float[] _visemeBuf = new float[MaxVisemes];
	float _sampleAccum;
	float _phase;
	float _smoothedAmplitude;
	float _peakLevel;
	int _columns = VoiceVisualizerConfig.DefaultColumns;

	public int Columns => _columns;
	public float SmoothedAmplitude => _smoothedAmplitude;
	public float PeakLevel => _peakLevel;

	public void Reset()
	{
		for ( var i = 0; i < MaxColumns; i++ )
		{
			_levels[i] = 0f;
			_targets[i] = 0f;
			_history[i] = 0f;
		}

		for ( var i = 0; i < MaxVisemes; i++ ) _visemeBuf[i] = 0f;

		_sampleAccum = 0f;
		_phase = 0f;
		_smoothedAmplitude = 0f;
		_peakLevel = 0f;
	}

	public float ColumnLevel( int index )
	{
		if ( index < 0 || index >= _columns ) return 0f;
		return _levels[index];
	}

	/// <summary>
	/// Advances the waveform by <paramref name="dt"/> seconds using the speaker's live amplitude and optional 15-band
	/// viseme weights from <c>Voice.Visemes</c>.
	/// </summary>
	public void Update( float amplitude, IReadOnlyList<float> visemes, float sensitivity, float dt, int columns )
	{
		if ( dt <= 0f || float.IsNaN( dt ) ) return;
		if ( dt > 0.1f ) dt = 0.1f;

		_columns = VoiceVisualizerConfig.ClampColumns( columns );
		var gain = sensitivity < VoiceVisualizerConfig.MinSensitivity ? VoiceVisualizerConfig.MinSensitivity : sensitivity;
		var raw = amplitude < 0f || float.IsNaN( amplitude ) ? 0f : amplitude;

		// Soft-knee loudness compression so both quiet speech and loud shouts fill the matrix expressively
		var boosted = raw * gain * 3.2f;
		var energy = boosted <= 0f ? 0f : boosted / (1f + boosted * 0.45f);
		if ( energy < SilenceFloor ) energy = 0f;
		if ( energy > 1f ) energy = 1f;

		var ampBlend = 1f - MathF.Exp( -(energy > _smoothedAmplitude ? AttackRate : ReleaseRate) * dt );
		_smoothedAmplitude = _smoothedAmplitude + (energy - _smoothedAmplitude) * ampBlend;
		if ( _smoothedAmplitude < 0.001f ) _smoothedAmplitude = 0f;

		_phase += dt * (4.5f + _smoothedAmplitude * 6.0f);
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

			// Slight natural roll-off on the far right (matching the reference waveform silhouette)
			var profile = 1.0f - 0.30f * u * u;

			var formant = 0f;
			if ( hasVisemes )
			{
				var vPos = u * (visemeCount - 1);
				var v0 = (int)vPos;
				var v1 = v0 + 1 < visemeCount ? v0 + 1 : v0;
				var vf = vPos - v0;
				var w0 = _visemeBuf[v0];
				var w1 = _visemeBuf[v1];
				formant = w0 + (w1 - w0) * vf;
			}

			// Combine rolling history with immediate speech energy so peaks react instantly and travel across the strip
			var baseSignal = hist * 0.62f + _smoothedAmplitude * 0.38f;
			var shaped = baseSignal * harmonic * profile;
			if ( hasVisemes && _smoothedAmplitude > 0.01f )
			{
				shaped = shaped * 0.72f + (formant * _smoothedAmplitude * profile) * 0.55f;
			}

			if ( shaped < 0.002f ) shaped = 0f;
			if ( shaped > 1f ) shaped = 1f;
			_targets[i] = shaped;
		}

		// Smooth each column with fast attack and controlled release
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
		}

		_peakLevel = peak;
	}
}
