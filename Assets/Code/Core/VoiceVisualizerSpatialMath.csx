/// <summary>
/// Engine-free spatial audio, proximity attenuation, stereo balance, smooth decay fade, and world-space bar scaling
/// helpers for the voice visualizer.
/// </summary>
public static class VoiceVisualizerSpatialMath
{
	public const float DefaultVisualRange = 1800f;
	public const float MinDistanceGain = 0.38f;
	public const float TailFadeSeconds = 0.20f;

	/// <summary>
	/// Soft distance attenuation in [<see cref="MinDistanceGain"/>, 1.0]: nearby speakers stay full-strength while
	/// distant voices across the map read noticeably softer without vanishing.
	/// </summary>
	public static float DistanceAttenuation( float distance, float maxDistance )
	{
		if ( float.IsNaN( distance ) || distance <= 0f ) return 1f;
		var range = maxDistance > 100f ? maxDistance : DefaultVisualRange;
		var t = distance / range;
		if ( t >= 1f ) return MinDistanceGain;
		var falloff = 1f - t * t * (3f - 2f * t); // smoothstep falloff
		return MinDistanceGain + (1f - MinDistanceGain) * falloff;
	}

	/// <summary>
	/// Gentle stereo column bias for normalized column <paramref name="u"/> in [0, 1] and camera right dot
	/// <paramref name="pan"/> in [-1, 1] (-1 = left of viewer, +1 = right of viewer).
	/// </summary>
	public static float StereoPanWeight( float pan, float u )
	{
		if ( float.IsNaN( pan ) ) return 1f;
		if ( pan < -1f ) pan = -1f;
		if ( pan > 1f ) pan = 1f;
		var centered = (u - 0.5f) * 2f; // -1 on left, +1 on right
		var bias = 1f + pan * centered * 0.22f;
		if ( bias < 0.76f ) return 0.76f;
		if ( bias > 1.18f ) return 1.18f;
		return bias;
	}

	/// <summary>
	/// Smooth fade alpha in [0, 1] for a speaker card over the tail of <paramref name="holdSeconds"/>.
	/// Always 1 while actively recording or well within the hold window.
	/// </summary>
	public static float ComputeFadeAlpha( float lastPlayed, float holdSeconds, bool isRecording )
	{
		if ( isRecording ) return 1f;
		if ( float.IsNaN( lastPlayed ) || lastPlayed <= 0f ) return 1f;
		var hold = holdSeconds < VoiceVisualizerConfig.MinHoldSeconds ? VoiceVisualizerConfig.MinHoldSeconds : holdSeconds;
		var fadeWindow = MathF.Min( TailFadeSeconds, hold * 0.45f );
		var fadeStart = hold - fadeWindow;
		if ( lastPlayed <= fadeStart ) return 1f;
		if ( lastPlayed >= hold ) return 0f;
		var remain = (hold - lastPlayed) / fadeWindow;
		return remain * remain; // clean ease-out decay
	}

	/// <summary>Scale multiplier in [0.65, 1.05] for a diegetic overhead world-space visualizer bar.</summary>
	public static float WorldBarScale( float distance, float maxDistance )
	{
		if ( float.IsNaN( distance ) || distance <= 0f ) return 1.05f;
		var range = maxDistance > 100f ? maxDistance : DefaultVisualRange;
		var t = distance / range;
		if ( t >= 1f ) return 0.65f;
		return 1.05f - 0.40f * MathF.Sqrt( t );
	}

	/// <summary>Distance opacity in [0, 1] for a diegetic overhead world-space visualizer bar.</summary>
	public static float WorldBarAlpha( float distance, float maxDistance )
	{
		if ( float.IsNaN( distance ) || distance < 0f ) return 0f;
		var range = maxDistance > 100f ? maxDistance : DefaultVisualRange;
		if ( distance >= range ) return 0f;
		var fadeStart = range * 0.68f;
		if ( distance <= fadeStart ) return 1f;
		var remain = (range - distance) / (range - fadeStart);
		return remain * remain;
	}
}
