/// <summary>
/// Starts the visualizer in every scene: the host's <see cref="VoiceVisualizerNet"/>, and on a player's machine their
/// <see cref="VoiceVisualizerHud"/>. Looks once a second, so both come back after a save is loaded, the host changes or
/// scripts reload.
/// </summary>
public sealed class VoiceVisualizerBoot : GameObjectSystem, Component.ISceneStage
{
	const float EverySeconds = 1f;

	float _lookedAt = -100f;

	public VoiceVisualizerBoot( Scene scene ) : base( scene )
	{
	}

	public void Start()
	{
		if ( RealTime.Now - _lookedAt < EverySeconds ) return;
		_lookedAt = RealTime.Now;
		if ( Scene is null || Scene.IsEditor ) return;
		VoiceVisualizerNet.EnsureHost( Scene );
		VoiceVisualizerHud.Ensure( Scene );
	}

	public void End()
	{
	}
}
