/// <summary>
/// Who is talking. Looks for new speakers 20 times a second and reads only those who are speaking, so a server full of
/// quiet players costs next to nothing. Players you muted are left out.
/// </summary>
public sealed class VoiceVisualizerVoiceFeed
{
	public const int MaxSpeakers = 12;
	const float ScanSeconds = 0.05f;
	const float VoicesSeconds = 0.5f;
	const float SightSeconds = 0.15f;
	// Sandbox's voice sits at the mouth, its nameplate above the head
	const float HeadAboveVoice = 34f;

	List<Voice> _voices = new List<Voice>();
	List<VoiceVisualizerSpeaker> _speakers = new List<VoiceVisualizerSpeaker>();
	VoiceVisualizerDemoSignal _demo = new VoiceVisualizerDemoSignal();
	VoiceVisualizerSpeaker _preview;
	float _voicesAt = -100f;
	float _scannedAt = -100f;

	/// <summary>Everyone with a card, in the order they started.</summary>
	public List<VoiceVisualizerSpeaker> Speakers => _speakers;

	/// <summary>Finds who started talking. Those who stopped stay in <see cref="Speakers"/> until <see cref="Remove"/>.</summary>
	public void Scan( Scene scene, VoiceVisualizerConfig config, VoiceVisualizerNet net )
	{
		var now = RealTime.Now;
		if ( net is not null && net.PreviewLeft > 0f )
		{
			if ( _preview is null )
			{
				_preview = new VoiceVisualizerSpeaker();
				_speakers.Add( _preview );
			}

			_preview.Name = net.PreviewName;
			_preview.SteamId = net.PreviewSteamId;
		}

		if ( now - _scannedAt < ScanSeconds ) return;
		_scannedAt = now;
		if ( now - _voicesAt >= VoicesSeconds )
		{
			_voicesAt = now;
			_voices.Clear();
			foreach ( var voice in scene.GetAllComponents<Voice>() ) _voices.Add( voice );
		}

		var hold = config.HoldSeconds;
		for ( var i = 0; i < _voices.Count; i++ )
		{
			var voice = _voices[i];
			if ( !voice.IsValid() ) continue;
			if ( voice.LastPlayed.Relative >= hold && !(config.MicFeedback && voice.IsRecording) ) continue;
			if ( _speakers.Count >= MaxSpeakers || Has( voice ) ) continue;

			var owner = voice.Network.Owner;
			if ( owner is null || Sandbox.Platform.VoiceChat.IsMuted( owner ) ) continue;
			var local = Connection.Local;
			var isLocal = local is not null && owner.Id == local.Id;
			if ( isLocal && !config.ShowSelf ) continue;

			var speaker = new VoiceVisualizerSpeaker();
			speaker.Voice = voice;
			speaker.SteamId = owner.SteamId.ToString();
			speaker.Name = string.IsNullOrWhiteSpace( owner.DisplayName ) ? speaker.SteamId : owner.DisplayName;
			speaker.IsLocal = isLocal;
			_speakers.Add( speaker );
		}
	}

	bool Has( Voice voice )
	{
		for ( var i = 0; i < _speakers.Count; i++ )
		{
			if ( _speakers[i].Voice == voice ) return true;
		}

		return false;
	}

	/// <summary>Reads the speaker's voice as it is now. False once they are done, or gone.</summary>
	public bool Read( VoiceVisualizerSpeaker speaker, VoiceVisualizerConfig config, VoiceVisualizerNet net )
	{
		if ( speaker.Voice is null ) return ReadPreview( speaker, config, net );
		var voice = speaker.Voice;
		if ( !voice.IsValid() ) return false;

		speaker.MicOpen = speaker.IsLocal && config.MicFeedback && voice.IsRecording;
		var silent = voice.LastPlayed.Relative;
		if ( silent >= config.HoldSeconds && !speaker.MicOpen ) return false;

		speaker.Fade = config.SmoothMotion ? VoiceVisualizerSpatialMath.ComputeFadeAlpha( silent, config.HoldSeconds, speaker.MicOpen ) : 1f;
		speaker.Amplitude = voice.Amplitude;
		// Reading these keeps the engine's lipsync analysis going for this voice: only for styles that draw it, unless
		// the player's own face already uses it
		var lipsync = voice.LipSync;
		speaker.Visemes = lipsync && VoiceVisualizerStyles.IsSpectrum( config.Style ) ? voice.Visemes : null;
		speaker.Laughter = lipsync && config.LaughterShimmer && voice.Renderer.IsValid() ? voice.LaughterScore : 0f;
		return true;
	}

	bool ReadPreview( VoiceVisualizerSpeaker speaker, VoiceVisualizerConfig config, VoiceVisualizerNet net )
	{
		var left = net is not null ? net.PreviewLeft : 0f;
		if ( left <= 0f ) return false;
		speaker.Amplitude = _demo.Sample( RealTime.Now );
		speaker.Visemes = _demo.Visemes;
		speaker.Laughter = config.LaughterShimmer ? _demo.LaughterScore : 0f;
		speaker.Fade = config.SmoothMotion ? MathF.Min( 1f, left / 0.25f ) : 1f;
		return true;
	}

	/// <summary>Where the speaker is seen from <paramref name="camera"/>, for the bar over their head.</summary>
	public void Place( Scene scene, VoiceVisualizerSpeaker speaker, CameraComponent camera, VoiceVisualizerConfig config )
	{
		var voice = speaker.Voice;
		if ( voice is null || speaker.IsLocal || !camera.IsValid() )
		{
			speaker.InView = false;
			return;
		}

		var eye = camera.WorldPosition;
		var mouth = voice.WorldPosition;
		var toMouth = mouth - eye;
		speaker.Distance = toMouth.Length;
		speaker.Head = mouth + Vector3.Up * HeadAboveVoice;

		// A voice heard at the same volume everywhere is drawn at the same size everywhere
		var placed = config.SpatialAudio && voice.WorldspacePlayback;
		speaker.Size = placed ? VoiceVisualizerSpatialMath.DistanceAttenuation( speaker.Distance, VoiceVisualizerSpatialMath.VisualRange ) : 1f;
		speaker.Pan = placed && speaker.Distance > 1f ? Vector3.Dot( camera.WorldRotation.Right, toMouth / speaker.Distance ) : 0f;

		if ( !config.WorldBars || speaker.Distance >= VoiceVisualizerSpatialMath.VisualRange || Vector3.Dot( camera.WorldRotation.Forward, toMouth ) <= 0f )
		{
			speaker.InView = false;
			speaker.SeenAt = -100f;
			return;
		}

		if ( RealTime.Now - speaker.SeenAt < SightSeconds ) return;
		speaker.SeenAt = RealTime.Now;
		var trace = scene.Trace.Ray( eye, speaker.Head )
			.WithoutTags( "player", "playercontroller", "trigger", "ragdoll" )
			.IgnoreGameObjectHierarchy( voice.GameObject.Root )
			.Run();
		speaker.InView = !trace.Hit || trace.EndPosition.Distance( speaker.Head ) < 24f;
	}

	/// <summary>Takes the speaker at <paramref name="index"/> off the list.</summary>
	public void Remove( int index )
	{
		if ( _speakers[index] == _preview ) _preview = null;
		_speakers.RemoveAt( index );
	}
}
