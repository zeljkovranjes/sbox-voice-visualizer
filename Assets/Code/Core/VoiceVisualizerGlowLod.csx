/// <summary>
/// Level of detail for the visualizer's finishing shader. A fixed quality setting wins; on <c>auto</c> the level
/// follows the frame rate the player's machine and graphics settings actually reach, with hysteresis so it doesn't
/// flicker between levels: full bloom at a smooth frame rate, the saturation lift alone when frames slow, nothing
/// when they slow further. (s&amp;box doesn't let scripts read the video settings themselves.)
/// </summary>
public sealed class VoiceVisualizerGlowLod
{
	public const int Off = 0;
	public const int Low = 1;
	public const int High = 2;

	const float HighToLowFps = 50f;
	const float LowToHighFps = 58f;
	const float LowToOffFps = 32f;
	const float OffToLowFps = 40f;
	const float Smoothing = 0.04f;

	float _frameSeconds = 1f / 60f;
	int _auto = High;

	/// <summary>The level the auto setting has settled on.</summary>
	public int AutoLevel => _auto;

	/// <summary>Smoothed frames per second seen so far.</summary>
	public float FramesPerSecond => 1f / _frameSeconds;

	/// <summary>The level to draw at for the <paramref name="quality"/> setting (<c>auto</c>, <c>high</c>, <c>low</c>, <c>off</c>).</summary>
	public int Level( string quality )
	{
		var key = VoiceVisualizerConfig.NormalizeGlow( quality );
		if ( key == VoiceVisualizerConfig.GlowHigh ) return High;
		if ( key == VoiceVisualizerConfig.GlowLow ) return Low;
		if ( key == VoiceVisualizerConfig.GlowOff ) return Off;
		return _auto;
	}

	/// <summary>Feeds one frame's real duration in seconds; pauses and hitches over half a second are ignored.</summary>
	public void Observe( float seconds )
	{
		if ( seconds <= 0f || seconds > 0.5f || float.IsNaN( seconds ) ) return;
		_frameSeconds += (seconds - _frameSeconds) * Smoothing;
		var fps = 1f / _frameSeconds;

		if ( _auto == High && fps < HighToLowFps ) _auto = Low;
		else if ( _auto == Low && fps < LowToOffFps ) _auto = Off;
		else if ( _auto == Off && fps > OffToLowFps ) _auto = Low;
		else if ( _auto == Low && fps > LowToHighFps ) _auto = High;
	}
}
