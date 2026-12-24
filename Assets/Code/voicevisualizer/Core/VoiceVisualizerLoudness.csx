/// <summary>
/// How loud one speaker is, 0 to 1, judged against their own voice and room. Works in decibels, the way loudness is
/// heard: it learns the background noise between words and shows nothing for it, learns how loud this person speaks and
/// fits their voice to the display, and still draws a whisper smaller than a shout. Engine-free.
/// </summary>
public sealed class VoiceVisualizerLoudness
{
	const float SilentDb = -90f;
	const float QuietestFloor = -62f;
	// Sound above this is never taken for background noise, so a long held note stays visible
	const float LoudestFloor = -38f;
	const float AboveFloor = 6f;
	const float WindowSeconds = 1.5f;
	const float QuietestTop = -38f;
	const float StartTop = -20f;
	// What counts as this speaker's full height lies this far above their usual peaks, and this much below it is empty
	const float Headroom = 2f;
	const float MostRange = 24f;
	const float LeastRange = 16f;
	const float TopFallPerSecond = 4f;
	const float AttackSeconds = 0.014f;
	const float ReleaseSeconds = 0.08f;
	const float CrestHoldSeconds = 0.05f;
	const float CrestFallPerSecond = 3f;
	const float LeastCrestFall = 1.2f;
	const float AverageSeconds = 0.16f;

	float _windowLow = 0f;
	float _lastLow = 0f;
	float _windowAge;
	float _top = StartTop;
	float _average;
	float _crestHold;

	/// <summary>The smoothed voice: up at once with a syllable, down gently after it.</summary>
	public float Level { get; private set; }

	/// <summary>The recent peak over <see cref="Level"/>, never below it.</summary>
	public float Crest { get; private set; }

	/// <summary>How far the voice is above (or below) its own average of the last moment, -1 to 1.</summary>
	public float Swing { get; private set; }

	/// <summary>The learned background noise in decibels.</summary>
	public float NoiseFloor { get; private set; } = QuietestFloor;

	public void Reset()
	{
		_windowLow = 0f;
		_lastLow = 0f;
		_windowAge = 0f;
		_top = StartTop;
		_average = 0f;
		_crestHold = 0f;
		Level = 0f;
		Crest = 0f;
		Swing = 0f;
		NoiseFloor = QuietestFloor;
	}

	/// <summary>Takes the amplitude (0 to 1) heard now, times <paramref name="boost"/>, <paramref name="dt"/> seconds after the last.</summary>
	public void Update( float amplitude, float boost, float dt )
	{
		var heard = amplitude * boost;
		var db = heard > 0.00003f ? 20f * MathF.Log10( heard ) : SilentDb;

		// Nothing arrives while the microphone's gate is shut: that says nothing about the room
		if ( db > SilentDb )
		{
			if ( db < _windowLow ) _windowLow = db;
			_windowAge += dt;
			if ( _windowAge >= WindowSeconds )
			{
				_windowAge = 0f;
				_lastLow = _windowLow;
				_windowLow = db;
			}

			NoiseFloor = Math.Clamp( MathF.Min( _windowLow, _lastLow ), QuietestFloor, LoudestFloor );
		}

		var gate = NoiseFloor + AboveFloor;
		if ( db > _top ) _top += (MathF.Min( db, 0f ) - _top) * (1f - MathF.Exp( -dt / 0.05f ));
		else if ( db > gate && db > _top - 20f && _top > QuietestTop ) _top -= TopFallPerSecond * dt;

		var high = _top + Headroom;
		var low = MathF.Max( gate, high - MostRange );
		var target = 0f;
		if ( db > low )
		{
			var share = MathF.Min( 1f, (db - low) / MathF.Max( LeastRange, high - low ) );
			// The voice's own dynamics, sized by how loud it really is: a whisper fills about two thirds
			var presence = 0.66f + 0.34f * Math.Clamp( 1f - _top / QuietestTop, 0f, 1f );
			target = MathF.Pow( share, 1.4f ) * presence;
		}

		Level += (target - Level) * (1f - MathF.Exp( -dt / (target > Level ? AttackSeconds : ReleaseSeconds) ));
		if ( Level < 0.004f ) Level = 0f;

		if ( Level >= Crest )
		{
			Crest = Level;
			_crestHold = CrestHoldSeconds;
		}
		else if ( _crestHold > 0f ) _crestHold -= dt;
		else Crest = MathF.Max( Level, Crest - MathF.Max( LeastCrestFall, CrestFallPerSecond * Crest ) * dt );
		if ( Crest < 0.004f ) Crest = 0f;

		_average += (Level - _average) * (1f - MathF.Exp( -dt / AverageSeconds ));
		if ( _average < 0.002f ) _average = 0f;
		Swing = Math.Clamp( (Level - _average) * 2.6f, -1f, 1f );
	}
}
