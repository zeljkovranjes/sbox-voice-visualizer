/// <summary>
/// Whether to draw the bloom. On <c>auto</c> it follows the frame rate this machine really reaches at its graphics
/// settings, which scripts can't read: off under 50 frames a second, back on from 58. Engine-free.
/// </summary>
public sealed class VoiceVisualizerGlowLod
{
	const float OffBelowFps = 50f;
	const float OnAboveFps = 58f;
	const float Smoothing = 0.04f;

	float _frameSeconds = 1f / 60f;
	bool _smooth = true;

	public bool Shows( string setting )
	{
		if ( setting == VoiceVisualizerConfig.GlowOn ) return true;
		return setting != VoiceVisualizerConfig.GlowOff && _smooth;
	}

	/// <summary>One frame took this long. Pauses and hitches over half a second don't count.</summary>
	public void Observe( float seconds )
	{
		if ( !(seconds > 0f) || seconds > 0.5f ) return;
		_frameSeconds += (seconds - _frameSeconds) * Smoothing;
		if ( _smooth ) _smooth = _frameSeconds < 1f / OffBelowFps;
		else _smooth = _frameSeconds < 1f / OnAboveFps;
	}
}
