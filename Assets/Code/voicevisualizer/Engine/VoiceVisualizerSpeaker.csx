/// <summary>Someone who is talking, from their first sound until their card has faded out: their voice as heard now.</summary>
public sealed class VoiceVisualizerSpeaker
{
	/// <summary>Their voice component; null for the preview.</summary>
	public Voice Voice { get; set; }
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public bool IsLocal { get; set; }

	/// <summary>Their push-to-talk key is held, perhaps before a word.</summary>
	public bool MicOpen { get; set; }
	public float Amplitude { get; set; }
	public IReadOnlyList<float> Visemes { get; set; }
	public float Laughter { get; set; }
	public float Fade { get; set; } = 1f;

	/// <summary>How large to draw them and which way to lean, for a voice that comes from a place in the world.</summary>
	public float Size { get; set; } = 1f;
	public float Pan { get; set; }

	/// <summary>Where the bar over their head goes, when it can be seen.</summary>
	public bool InView { get; set; }
	public Vector3 Head { get; set; }
	public float Distance { get; set; }

	/// <summary>When their head was last checked for something in front of it.</summary>
	public float SeenAt { get; set; } = -100f;
	public VoiceVisualizerCard Card { get; set; }
}
