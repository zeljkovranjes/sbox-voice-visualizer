/// <summary>
/// Snapshot of one currently active voice speaker read from the scene.
/// </summary>
public sealed class VoiceVisualizerSpeakerSample
{
	public ulong SteamId { get; set; }
	public string DisplayName { get; set; } = "";
	public float Amplitude { get; set; }
	public IReadOnlyList<float> Visemes { get; set; }
	public bool IsLocal { get; set; }
	public bool IsDemo { get; set; }
}
