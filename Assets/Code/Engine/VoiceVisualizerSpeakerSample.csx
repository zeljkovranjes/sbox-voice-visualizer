/// <summary>
/// Snapshot of one currently active voice speaker read from the scene, including spatial proximity/direction,
/// lipsync visemes, laughter score, local recording state, and world-space visibility for overhead bars.
/// </summary>
public sealed class VoiceVisualizerSpeakerSample
{
	public string SteamId { get; set; } = "";
	public string DisplayName { get; set; } = "";
	public float Amplitude { get; set; }
	public IReadOnlyList<float> Visemes { get; set; }
	public float LaughterScore { get; set; }
	public bool IsLocal { get; set; }
	public bool IsRecording { get; set; }
	public bool IsDemo { get; set; }
	public float LastPlayed { get; set; }
	public float FadeAlpha { get; set; } = 1f;
	public bool HasWorldPosition { get; set; }
	public Vector3 HeadWorldPosition { get; set; }
	public float Distance { get; set; }
	public float MaxDistance { get; set; } = VoiceVisualizerSpatialMath.DefaultVisualRange;
	public float StereoPan { get; set; }
	public float DistanceGain { get; set; } = 1f;
	public bool IsVisibleInWorld { get; set; }
}
