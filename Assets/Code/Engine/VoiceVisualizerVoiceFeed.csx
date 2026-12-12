/// <summary>
/// Collects active speakers from the scene's <see cref="Voice"/> components (skipping players the local player muted),
/// evaluates spatial proximity, stereo direction, and line-of-sight visibility for overhead world bars, injects demo
/// preview speech when active.
/// </summary>
public sealed class VoiceVisualizerVoiceFeed
{
	public const int MaxSpeakers = 12;
	const float HeadOffsetAboveVoice = 34f; // Sandbox Voice sits at mouth (~60u); Nameplate sits at ~82u

	List<VoiceVisualizerSpeakerSample> _pool = new List<VoiceVisualizerSpeakerSample>();
	List<VoiceVisualizerSpeakerSample> _active = new List<VoiceVisualizerSpeakerSample>();
	VoiceVisualizerDemoSignal _demo = new VoiceVisualizerDemoSignal();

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
			if ( Sandbox.Platform.VoiceChat.IsMuted( owner ) ) continue;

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
}
