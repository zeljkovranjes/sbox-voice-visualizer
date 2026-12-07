/// <summary>
/// Collects active speakers from Sandbox's <see cref="Voice"/> components (filtering muted players via
/// <see cref="SandboxVoice"/>), injects demo preview speech when active, and toggles Sandbox's default
/// <c>Facepunch.UI.Voices</c> HUD cleanly while the visualizer replaces it.
/// </summary>
public sealed class VoiceVisualizerVoiceFeed
{
	public const int MaxSpeakers = 12;

	List<VoiceVisualizerSpeakerSample> _pool = new List<VoiceVisualizerSpeakerSample>();
	List<VoiceVisualizerSpeakerSample> _active = new List<VoiceVisualizerSpeakerSample>();
	VoiceVisualizerDemoSignal _demo = new VoiceVisualizerDemoSignal();
	bool _hidDefaultVoices;
	float _hudCheckAt = -100f;

	public VoiceVisualizerVoiceFeed()
	{
		for ( var i = 0; i < MaxSpeakers; i++ )
		{
			_pool.Add( new VoiceVisualizerSpeakerSample() );
		}
	}

	/// <summary>Fills and returns the active speaker list for this frame (reused buffer; zero allocations).</summary>
	public List<VoiceVisualizerSpeakerSample> Collect( Scene scene, VoiceVisualizerConfig config, VoiceVisualizerNet net )
	{
		_active.Clear();
		if ( scene is null || config is null || !config.Enabled ) return _active;

		var local = Connection.Local;
		var used = 0;

		foreach ( var voice in scene.GetAllComponents<Voice>() )
		{
			if ( used >= MaxSpeakers ) break;
			if ( voice is null || !voice.IsValid() || voice.GameObject.IsDestroyed ) continue;

			var owner = voice.Network.Owner;
			if ( owner is null ) continue;

			var isLocal = local is not null && owner.Id == local.Id;
			if ( isLocal && !config.ShowSelf ) continue;
			if ( SandboxVoice.IsMuted( owner.SteamId ) ) continue;

			var speaking = voice.LastPlayed < config.HoldSeconds || (isLocal && voice.IsRecording);
			if ( !speaking ) continue;

			var sample = _pool[used];
			sample.SteamId = owner.SteamId;
			sample.DisplayName = string.IsNullOrWhiteSpace( owner.DisplayName ) ? owner.SteamId.ToString() : owner.DisplayName;
			sample.Amplitude = voice.Amplitude;
			sample.Visemes = voice.LipSync ? voice.Visemes : null;
			sample.IsLocal = isLocal;
			sample.IsDemo = false;
			_active.Add( sample );
			used++;
		}

		if ( net is not null && net.IsValid() && net.DemoRemaining > 0f && used < MaxSpeakers )
		{
			var sample = _pool[used];
			sample.SteamId = net.DemoSteamId;
			sample.DisplayName = string.IsNullOrWhiteSpace( net.DemoSpeakerName ) ? "Voice Preview" : net.DemoSpeakerName;
			sample.Amplitude = _demo.Sample( RealTime.Now );
			sample.Visemes = _demo.Visemes;
			sample.IsLocal = false;
			sample.IsDemo = true;
			_active.Add( sample );
		}

		return _active;
	}

	/// <summary>Hides or restores Sandbox's built-in voice list component according to configuration.</summary>
	public void SyncDefaultHud( Scene scene, VoiceVisualizerConfig config )
	{
		if ( scene is null ) return;
		var shouldHide = config is not null && config.Enabled && config.ReplaceDefaultHud;
		if ( !shouldHide && !_hidDefaultVoices ) return;
		if ( shouldHide && _hidDefaultVoices && RealTime.Now - _hudCheckAt < 1.0f ) return;
		_hudCheckAt = RealTime.Now;

		foreach ( var voices in scene.GetAllComponents<Facepunch.UI.Voices>() )
		{
			if ( voices is null || !voices.IsValid() ) continue;
			if ( shouldHide )
			{
				if ( voices.Enabled ) voices.Enabled = false;
				_hidDefaultVoices = true;
			}
			else
			{
				if ( !voices.Enabled ) voices.Enabled = true;
			}
		}

		if ( !shouldHide ) _hidDefaultVoices = false;
	}

	/// <summary>Restores Sandbox's built-in voice list if this feed hid it.</summary>
	public void RestoreDefaultHud( Scene scene )
	{
		if ( !_hidDefaultVoices || scene is null ) return;
		foreach ( var voices in scene.GetAllComponents<Facepunch.UI.Voices>() )
		{
			if ( voices is not null && voices.IsValid() && !voices.Enabled )
			{
				voices.Enabled = true;
			}
		}

		_hidDefaultVoices = false;
	}
}
