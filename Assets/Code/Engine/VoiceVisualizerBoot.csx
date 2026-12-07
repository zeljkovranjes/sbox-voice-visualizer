/// <summary>
/// Bootstraps the voice visualizer automatically in Sandbox scenes: spawns the host's <see cref="VoiceVisualizerNet"/>
/// and ensures each client's local <see cref="VoiceVisualizerHud"/> exists on join, save load, or mid-game script load.
/// </summary>
public sealed class VoiceVisualizerBoot : GameObjectSystem, Global.IConnectionEvents, Global.ISaveEvents, Component.ISceneStage
{
	const float EnsureIntervalSeconds = 1.0f;

	float _lastCheckAt = -100f;

	public VoiceVisualizerBoot( Scene scene ) : base( scene )
	{
	}

	public void OnConnecting( ConnectingEvent e )
	{
		EnsureAll();
	}

	public void OnPlayerJoined( PlayerData playerData )
	{
		EnsureAll();
	}

	public void BeforeSave( string filename )
	{
	}

	public void AfterSave( string filename )
	{
	}

	public void BeforeLoad( string filename )
	{
	}

	public void AfterLoad( string filename )
	{
		EnsureAll();
	}

	public void Start()
	{
		if ( Scene is null || Scene.IsEditor ) return;
		if ( RealTime.Now - _lastCheckAt < EnsureIntervalSeconds ) return;
		_lastCheckAt = RealTime.Now;
		EnsureAll();
	}

	public void End()
	{
	}

	void EnsureAll()
	{
		if ( Scene is null || Scene.IsEditor ) return;
		if ( VoiceVisualizerNet.IsHostMachine() )
		{
			VoiceVisualizerNet.EnsureHost( Scene );
		}

		VoiceVisualizerHud.Ensure( Scene );
	}
}
