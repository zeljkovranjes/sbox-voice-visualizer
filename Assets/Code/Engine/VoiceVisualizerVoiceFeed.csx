/// <summary>
/// Collects active speakers from Sandbox's <see cref="Voice"/> components (filtering muted players via
/// <see cref="SandboxVoice"/>), evaluates spatial proximity, stereo direction, and line-of-sight visibility for
/// overhead world bars, injects demo preview speech when active, and toggles Sandbox's default
/// <c>Facepunch.UI.Voices</c> HUD cleanly while the visualizer replaces it.
/// </summary>
public sealed class VoiceVisualizerVoiceFeed
{
	public const int MaxSpeakers = 12;
	const float HeadOffsetAboveVoice = 34f; // Sandbox Voice sits at mouth (~60u); Nameplate sits at ~82u

	List<VoiceVisualizerSpeakerSample> _pool = new List<VoiceVisualizerSpeakerSample>();
	List<VoiceVisualizerSpeakerSample> _active = new List<VoiceVisualizerSpeakerSample>();
	List<Facepunch.UI.Voices> _hiddenVoices = new List<Facepunch.UI.Voices>();
	VoiceVisualizerDemoSignal _demo = new VoiceVisualizerDemoSignal();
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
		var camera = scene.Camera;
		var hasCamera = camera is not null && camera.IsValid();
		var camPos = hasCamera ? camera.WorldPosition : Vector3.Zero;
		var camForward = hasCamera ? camera.WorldRotation.Forward : Vector3.Forward;
		var camRight = hasCamera ? camera.WorldRotation.Right : Vector3.Right;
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

			var recordingLocal = isLocal && voice.IsRecording;
			var lastPlayed = voice.LastPlayed.Relative;
			var speaking = lastPlayed < config.HoldSeconds || (recordingLocal && config.MicFeedback);
			if ( !speaking ) continue;

			var sample = _pool[used];
			var steamId = owner.SteamId.ToString();
			sample.SteamId = steamId;
			sample.DisplayName = string.IsNullOrWhiteSpace( owner.DisplayName ) ? steamId : owner.DisplayName;
			sample.Amplitude = voice.Amplitude;
			sample.Visemes = voice.LipSync ? voice.Visemes : null;
			sample.LaughterScore = voice.LipSync && config.LaughterShimmer ? voice.LaughterScore : 0f;
			sample.IsLocal = isLocal;
			sample.IsRecording = recordingLocal;
			sample.IsDemo = false;
			sample.LastPlayed = lastPlayed;
			sample.FadeAlpha = config.SmoothMotion
				? VoiceVisualizerSpatialMath.ComputeFadeAlpha( lastPlayed, config.HoldSeconds, recordingLocal && config.MicFeedback )
				: 1f;

			if ( !isLocal && hasCamera )
			{
				var mouthPos = voice.WorldPosition;
				var headPos = mouthPos + Vector3.Up * HeadOffsetAboveVoice;
				var delta = mouthPos - camPos;
				var dist = delta.Length;
				var visualRange = voice.Distance > 100f && voice.Distance < VoiceVisualizerSpatialMath.DefaultVisualRange
					? voice.Distance
					: VoiceVisualizerSpatialMath.DefaultVisualRange;

				sample.HasWorldPosition = true;
				sample.HeadWorldPosition = headPos;
				sample.Distance = dist;
				sample.MaxDistance = visualRange;
				sample.StereoPan = dist > 1f ? Vector3.Dot( camRight, delta / dist ) : 0f;
				sample.DistanceGain = config.SpatialAudio
					? VoiceVisualizerSpatialMath.DistanceAttenuation( dist, visualRange )
					: 1f;

				var visible = false;
				if ( config.WorldBars && dist < visualRange )
				{
					var toHead = headPos - camPos;
					if ( Vector3.Dot( camForward, toHead ) > 0f )
					{
						var tr = scene.Trace.Ray( camPos, headPos )
							.WithoutTags( "player", "playercontroller", "trigger", "ragdoll" )
							.IgnoreGameObjectHierarchy( voice.GameObject.Root )
							.Run();
						visible = !tr.Hit || tr.EndPosition.Distance( headPos ) < 24f;
					}
				}

				sample.IsVisibleInWorld = visible;
			}
			else
			{
				sample.HasWorldPosition = false;
				sample.HeadWorldPosition = Vector3.Zero;
				sample.Distance = 0f;
				sample.MaxDistance = VoiceVisualizerSpatialMath.DefaultVisualRange;
				sample.StereoPan = 0f;
				sample.DistanceGain = 1f;
				sample.IsVisibleInWorld = false;
			}

			_active.Add( sample );
			used++;
		}

		if ( net is not null && net.IsValid() && net.DemoRemaining > 0f && used < MaxSpeakers )
		{
			var sample = _pool[used];
			sample.SteamId = net.DemoSteamId ?? "";
			sample.DisplayName = string.IsNullOrWhiteSpace( net.DemoSpeakerName ) ? "Voice Preview" : net.DemoSpeakerName;
			sample.Amplitude = _demo.Sample( RealTime.Now );
			sample.Visemes = _demo.Visemes;
			sample.LaughterScore = config.LaughterShimmer ? _demo.LaughterScore : 0f;
			sample.IsLocal = false;
			sample.IsRecording = false;
			sample.IsDemo = true;
			sample.LastPlayed = 0f;
			sample.FadeAlpha = config.SmoothMotion && net.DemoRemaining < 0.25f ? net.DemoRemaining / 0.25f : 1f;
			sample.HasWorldPosition = false;
			sample.HeadWorldPosition = Vector3.Zero;
			sample.Distance = 0f;
			sample.MaxDistance = VoiceVisualizerSpatialMath.DefaultVisualRange;
			sample.StereoPan = config.SpatialAudio ? _demo.StereoPan : 0f;
			sample.DistanceGain = 1f;
			sample.IsVisibleInWorld = false;
			_active.Add( sample );
		}

		return _active;
	}

	/// <summary>Hides or restores Sandbox's built-in voice list component according to configuration.</summary>
	public void SyncDefaultHud( Scene scene, VoiceVisualizerConfig config )
	{
		if ( scene is null ) return;
		var shouldHide = config is not null && config.Enabled && config.ReplaceDefaultHud;
		if ( !shouldHide )
		{
			if ( _hiddenVoices.Count > 0 ) RestoreDefaultHud();
			return;
		}

		if ( _hiddenVoices.Count > 0 && RealTime.Now - _hudCheckAt < 1.0f ) return;
		_hudCheckAt = RealTime.Now;

		for ( var i = _hiddenVoices.Count - 1; i >= 0; i-- )
		{
			var existing = _hiddenVoices[i];
			if ( existing is null || !existing.IsValid() ) _hiddenVoices.RemoveAt( i );
		}

		foreach ( var voices in scene.GetAllComponents<Facepunch.UI.Voices>() )
		{
			if ( voices is null || !voices.IsValid() || !voices.Enabled ) continue;
			if ( !_hiddenVoices.Contains( voices ) ) _hiddenVoices.Add( voices );
		}

		for ( var i = 0; i < _hiddenVoices.Count; i++ )
		{
			var voices = _hiddenVoices[i];
			if ( voices is not null && voices.IsValid() && voices.Enabled )
			{
				voices.Enabled = false;
			}
		}
	}

	/// <summary>Restores Sandbox's built-in voice list components previously hidden by this feed.</summary>
	public void RestoreDefaultHud()
	{
		if ( _hiddenVoices.Count == 0 ) return;
		for ( var i = 0; i < _hiddenVoices.Count; i++ )
		{
			var voices = _hiddenVoices[i];
			if ( voices is not null && voices.IsValid() && !voices.Enabled )
			{
				voices.Enabled = true;
			}
		}

		_hiddenVoices.Clear();
		_hudCheckAt = -100f;
	}
}
