/// <summary>
/// One pooled speaker row on the voice visualizer HUD supporting two formats:
/// <list type="bullet">
/// <item><c>inline</c>: exact Sandbox <c>230x38px</c> row with a <c>26px</c> Steam avatar, clipped name, and a
/// <c>104x30px</c> visualizer well flush right.</item>
/// <item><c>full</c>: the same <c>230x38px</c> card with the avatar and name in the same place, its visualizer filling
/// the whole card under them and a dark fade, so switching format never resizes or moves the card.</item>
/// </list>
/// Includes smooth enter/exit motion and voice-reactive border and avatar ring framing.
/// Styled in code so clients joining an editor-hosted game render identically without external stylesheets.
/// </summary>
public sealed class VoiceVisualizerCard
{
	public const float BaseCardWidth = 230f;
	public const float CardHeight = 38f;
	public const float InlineAvatarSize = 26f;
	public const float InlineWellWidth = 104f;
	public const float InlineWellHeight = 30f;

	const float PadX = 4f;
	const float InlinePadY = 3f;
	const float GapAvatar = 7f;
	const float InlineGapWell = 6f;
	// Share of a full card's width the compact styles leave for the avatar and name, and canvas pixels per screen pixel
	const float FullNameClearance = 0.42f;
	const float FullCanvasScale = 2f;
	const float InlineCanvasScale = 2.5f;
	const string FullScrim = "linear-gradient( to right, rgba( 12, 13, 16, 0.94 ) 0%, rgba( 12, 13, 16, 0.8 ) 34%, rgba( 12, 13, 16, 0.35 ) 52%, rgba( 12, 13, 16, 0 ) 68% )";
	const float EnterDurationSeconds = 0.14f;
	const float SlideDistancePx = 8f;

	Sandbox.UI.Panel _card;
	Sandbox.UI.Panel _header;
	Sandbox.UI.Panel _avatarWrap;
	Sandbox.UI.Image _avatarImage;
	Sandbox.UI.Label _name;
	Sandbox.UI.Panel _well;
	Sandbox.UI.Image _canvas;
	Sandbox.UI.Panel _scrim;

	VoiceVisualizerWaveform _waveform = new VoiceVisualizerWaveform();
	VoiceVisualizerBitmapRenderer _renderer = new VoiceVisualizerBitmapRenderer(
		VoiceVisualizerBitmapRenderer.InlineCanvasWidth,
		VoiceVisualizerBitmapRenderer.InlineCanvasHeight );

	string _assignedSteamId = "";
	bool _assignedDemo;
	string _loadedAvatarId = "";
	string _lastName = "";
	bool _visible;
	bool _avatarShown = true;
	string _appliedFormat = "";
	float _appliedScale = -1f;
	float _enterProgress;
	float _lastOpacity = -1f;
	int _lastSlideQuarterPx = int.MinValue;
	int _lastActivityStep = -1;
	bool _lastMicSilent;

	public VoiceVisualizerWaveform Waveform => _waveform;

	public VoiceVisualizerCard( Sandbox.UI.Panel parent )
	{
		_card = parent.AddChild<Sandbox.UI.Panel>();
		_card.Style.Position = PositionMode.Relative;
		_card.Style.FlexShrink = 0f;
		_card.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWindow();
		_card.Style.BorderWidth = Length.Pixels( 1f );
		_card.Style.BorderColor = VoiceVisualizerPalette.LineOutline();
		_card.Style.PointerEvents = PointerEvents.None;
		_card.Style.Display = DisplayMode.None;

		// Paint order: the well first so the full format can lay the fade and the header over it.
		// Inline lays the children out right to left, so the well still ends up on the right.
		_well = _card.AddChild<Sandbox.UI.Panel>();
		_well.Style.FlexShrink = 0f;
		_well.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWell();
		_well.Style.AlignItems = Align.Center;
		_well.Style.JustifyContent = Justify.Center;

		_canvas = _well.AddChild<Sandbox.UI.Image>();
		_canvas.Texture = _renderer.Texture;
		_canvas.Style.Width = Length.Percent( 100f );
		_canvas.Style.Height = Length.Percent( 100f );
		_canvas.Style.BackgroundSizeX = Length.Percent( 100f );
		_canvas.Style.BackgroundSizeY = Length.Percent( 100f );
		_canvas.Style.PointerEvents = PointerEvents.None;

		_scrim = _card.AddChild<Sandbox.UI.Panel>();
		_scrim.Style.Position = PositionMode.Absolute;
		_scrim.Style.Left = Length.Pixels( 0f );
		_scrim.Style.Top = Length.Pixels( 0f );
		_scrim.Style.Width = Length.Percent( 100f );
		_scrim.Style.Height = Length.Percent( 100f );
		_scrim.Style.PointerEvents = PointerEvents.None;
		_scrim.Style.Set( "background-image", FullScrim );
		_scrim.Style.Display = DisplayMode.None;

		_header = _card.AddChild<Sandbox.UI.Panel>();
		_header.Style.FlexDirection = FlexDirection.Row;
		_header.Style.AlignItems = Align.Center;
		_header.Style.MinWidth = Length.Pixels( 0f );

		_avatarWrap = _header.AddChild<Sandbox.UI.Panel>();
		_avatarWrap.Style.FlexShrink = 0f;
		_avatarWrap.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceAvatarWell();
		_avatarWrap.Style.BorderWidth = Length.Pixels( 1f );
		_avatarWrap.Style.BorderColor = VoiceVisualizerPalette.AvatarRingTint( 0f, false );
		_avatarWrap.Style.Overflow = OverflowMode.Hidden;

		_avatarImage = _avatarWrap.AddChild<Sandbox.UI.Image>();
		_avatarImage.Style.Width = Length.Percent( 100f );
		_avatarImage.Style.Height = Length.Percent( 100f );
		_avatarImage.Style.BackgroundSizeX = Length.Percent( 100f );
		_avatarImage.Style.BackgroundSizeY = Length.Percent( 100f );
		_avatarImage.Style.PointerEvents = PointerEvents.None;
		_name = _header.AddChild( new Sandbox.UI.Label( "" ) );
		_name.Style.FlexGrow = 1f;
		_name.Style.FlexShrink = 1f;
		_name.Style.MinWidth = Length.Pixels( 0f );
		_name.Style.FontFamily = "Gothic A1";
		_name.Style.FontWeight = 500;
		_name.Style.FontColor = VoiceVisualizerPalette.TextPrimary();
		_name.Style.WhiteSpace = WhiteSpace.NoWrap;
		_name.Style.Overflow = OverflowMode.Hidden;
		_name.Style.TextOverflow = TextOverflow.Ellipsis;
		_name.Style.Set( "text-shadow", "0px 1px 3px rgba( 0, 0, 0, 0.9 )" );
		ApplyLayout( VoiceVisualizerConfig.FormatInline, VoiceVisualizerConfig.DefaultScale );
	}

	/// <summary>Updates identity, layout, motion, waveform, and bitmap for one active speaker.</summary>
	public void UpdateSpeaker(
		VoiceVisualizerSpeakerSample sample,
		VoiceVisualizerConfig serverConfig,
		float dt,
		float now,
		bool isRightCorner,
		bool redraw,
		int glowLevel,
		string look )
	{
		var config = ResolveLook( serverConfig, look );
		var newlyShown = !_visible;
		if ( newlyShown )
		{
			_visible = true;
			_enterProgress = config.SmoothMotion ? 0f : 1f;
			_card.Style.Display = DisplayMode.Flex;
		}

		// Reset smoothing buffers when this pooled slot switches to a different speaker
		if ( _assignedSteamId != sample.SteamId || _assignedDemo != sample.IsDemo )
		{
			_assignedSteamId = sample.SteamId;
			_assignedDemo = sample.IsDemo;
			_waveform.Reset();
			_enterProgress = config.SmoothMotion ? 0f : 1f;
		}

		var format = VoiceVisualizerConfig.NormalizeFormat( config.Format );
		var isFull = format == VoiceVisualizerConfig.FormatFull;
		var canvasChanged = ApplyLayout( format, config.Scale );
		if ( canvasChanged ) _canvas.Texture = _renderer.Texture;

		UpdateSpeakerInfo( sample, config.ShowAvatars );

		var style = VoiceVisualizerStyles.Normalize( config.Style );
		var spectrum = VoiceVisualizerStyles.IsSpectrum( style );
		var effectiveCols = VoiceVisualizerStyles.IsHalftone( style )
			? VoiceVisualizerDotLayout.EffectiveColumns( _renderer.Width, _renderer.Height, config.Columns, config.HalfRows, 2.5f, isFull )
			: VoiceVisualizerStyles.ColumnsFor( style, config.Columns, isFull );

		_waveform.Update(
			sample.Amplitude,
			sample.Visemes,
			sample.LaughterScore,
			sample.DistanceGain,
			sample.StereoPan,
			config.Sensitivity,
			dt,
			effectiveCols,
			spectrum,
			config.PhoneticVisemes,
			config.LaughterShimmer,
			config.SpatialAudio,
			config.PeakHold );

		var micLiveSilent = config.MicFeedback && sample.IsLocal && sample.IsRecording && _waveform.PeakLevel < VoiceVisualizerDotLayout.ActiveThreshold;

		UpdateMotionAndFraming( sample, config, dt, isRightCorner, micLiveSilent );

		if ( redraw || canvasChanged || newlyShown )
		{
			var clearance = isFull ? FullNameClearance : 0f;
			var pixel = isFull ? FullCanvasScale : InlineCanvasScale;
			_renderer.Render( _waveform, style, effectiveCols, config.HalfRows, config.PeakHold, micLiveSilent, now, clearance, pixel, glowLevel, config.Tint );
		}
	}

	/// <summary>The settings this card last drew with: the server's, or the speaker's own look over them.</summary>
	public VoiceVisualizerConfig Config => _config;

	VoiceVisualizerConfig _config = new VoiceVisualizerConfig();
	VoiceVisualizerConfig _lookBase;
	string _lookKey = "";

	// The speaker's own style:tint:format over the server's settings, cloned only when either changes
	VoiceVisualizerConfig ResolveLook( VoiceVisualizerConfig server, string look )
	{
		var key = look ?? "";
		if ( key == "" )
		{
			_config = server;
			return server;
		}

		if ( key != _lookKey || _lookBase != server )
		{
			_lookKey = key;
			_lookBase = server;
			var copy = server.Clone();
			var parts = key.Split( ':' );
			if ( parts.Length > 0 && parts[0] != "" ) copy.Style = parts[0];
			if ( parts.Length > 1 && parts[1] != "" ) copy.Tint = parts[1];
			if ( parts.Length > 2 && parts[2] != "" ) copy.Format = parts[2];
			copy.Clamp();
			_lookConfig = copy;
		}

		_config = _lookConfig;
		return _lookConfig;
	}

	VoiceVisualizerConfig _lookConfig = new VoiceVisualizerConfig();

	/// <summary>Hides this pooled row when no speaker occupies it.</summary>
	public void Hide()
	{
		if ( !_visible ) return;
		_visible = false;
		_assignedSteamId = "";
		_assignedDemo = false;
		_enterProgress = 0f;
		_waveform.Reset();
		_card.Style.Display = DisplayMode.None;
	}

	void UpdateSpeakerInfo( VoiceVisualizerSpeakerSample sample, bool showAvatars )
	{
		var wantAvatar = showAvatars;
		if ( wantAvatar != _avatarShown )
		{
			_avatarShown = wantAvatar;
			_avatarWrap.Style.Display = wantAvatar ? DisplayMode.Flex : DisplayMode.None;
		}

		if ( wantAvatar )
		{
			var idText = sample.SteamId ?? "";
			if ( idText != _loadedAvatarId )
			{
				_loadedAvatarId = idText;
				if ( idText == "" ) _avatarImage.Texture = null;
				else _avatarImage.SetTexture( "avatar:" + idText );
			}
		}

		if ( sample.DisplayName != _lastName )
		{
			_lastName = sample.DisplayName;
			_name.Text = sample.DisplayName;
		}
	}

	void UpdateMotionAndFraming(
		VoiceVisualizerSpeakerSample sample,
		VoiceVisualizerConfig config,
		float dt,
		bool isRightCorner,
		bool micLiveSilent )
	{
		if ( config.SmoothMotion )
		{
			if ( _enterProgress < 1f )
			{
				_enterProgress += dt / EnterDurationSeconds;
				if ( _enterProgress > 1f ) _enterProgress = 1f;
			}

			// Ease-out cubic enter slide + opacity combined with tail fade-out
			var inv = 1f - _enterProgress;
			var eased = 1f - inv * inv * inv;
			var opacity = eased * sample.FadeAlpha;
			if ( MathF.Abs( opacity - _lastOpacity ) > 0.015f )
			{
				_lastOpacity = opacity;
				_card.Style.Opacity = opacity;
			}

			var slideDir = isRightCorner ? 1f : -1f;
			var slidePx = (1f - eased) * SlideDistancePx * slideDir;
			var quarterPx = (int)MathF.Round( slidePx * 4f );
			if ( quarterPx != _lastSlideQuarterPx )
			{
				_lastSlideQuarterPx = quarterPx;
				if ( quarterPx == 0 ) _card.Style.Set( "transform", "none" );
				else _card.Style.Set( "transform", $"translateX( {(quarterPx * 0.25f):0.##}px )" );
			}

			// Quantized voice-reactive border & avatar highlight (20 levels -> avoids redundant style churn)
			var activity = _waveform.SmoothedAmplitude;
			var step = (int)MathF.Round( activity * 20f );
			if ( step != _lastActivityStep || micLiveSilent != _lastMicSilent )
			{
				_lastActivityStep = step;
				_lastMicSilent = micLiveSilent;
				var q = step / 20f;
				_card.Style.BorderColor = VoiceVisualizerPalette.CardOutline( q );
				_avatarWrap.Style.BorderColor = VoiceVisualizerPalette.AvatarRingTint( q, micLiveSilent );
			}
		}
		else
		{
			if ( MathF.Abs( 1f - _lastOpacity ) > 0.005f )
			{
				_lastOpacity = 1f;
				_card.Style.Opacity = 1f;
			}

			if ( _lastSlideQuarterPx != 0 )
			{
				_lastSlideQuarterPx = 0;
				_card.Style.Set( "transform", "none" );
			}

			if ( _lastActivityStep != 0 || _lastMicSilent != micLiveSilent )
			{
				_lastActivityStep = 0;
				_lastMicSilent = micLiveSilent;
				_card.Style.BorderColor = VoiceVisualizerPalette.LineOutline();
				_avatarWrap.Style.BorderColor = VoiceVisualizerPalette.AvatarRingTint( 0f, micLiveSilent );
			}
		}
	}

	bool ApplyLayout( string format, float scale )
	{
		if ( format == _appliedFormat && MathF.Abs( scale - _appliedScale ) < 0.005f ) return false;
		_appliedFormat = format;
		_appliedScale = scale;

		var isFull = format == VoiceVisualizerConfig.FormatFull;
		var cardW = MathF.Round( BaseCardWidth * scale );
		var cardH = MathF.Round( CardHeight * scale );
		var padX = MathF.Round( PadX * scale );
		var padY = isFull ? 0f : MathF.Round( InlinePadY * scale );
		var avatar = MathF.Round( InlineAvatarSize * scale );

		_card.Style.FlexDirection = isFull ? FlexDirection.Row : FlexDirection.RowReverse;
		_card.Style.AlignItems = Align.Center;
		_card.Style.Width = Length.Pixels( cardW );
		_card.Style.Height = Length.Pixels( cardH );
		_card.Style.PaddingLeft = Length.Pixels( padX );
		_card.Style.PaddingRight = Length.Pixels( padX );
		_card.Style.PaddingTop = Length.Pixels( padY );
		_card.Style.PaddingBottom = Length.Pixels( padY );

		_header.Style.FlexGrow = 1f;
		_header.Style.FlexShrink = 1f;

		if ( isFull )
		{
			// The visualizer fills the card's whole inner box; the fade and header sit on top of it
			_well.Style.Position = PositionMode.Absolute;
			_well.Style.Left = Length.Pixels( 0f );
			_well.Style.Top = Length.Pixels( 0f );
			_well.Style.Width = Length.Percent( 100f );
			_well.Style.Height = Length.Percent( 100f );
			_well.Style.MarginLeft = Length.Pixels( 0f );
			_scrim.Style.Display = DisplayMode.Flex;
		}
		else
		{
			_well.Style.Position = PositionMode.Relative;
			_well.Style.Left = null;
			_well.Style.Top = null;
			_well.Style.Width = Length.Pixels( MathF.Round( InlineWellWidth * scale ) );
			_well.Style.Height = Length.Pixels( MathF.Round( InlineWellHeight * scale ) );
			_well.Style.MarginLeft = Length.Pixels( MathF.Round( InlineGapWell * scale ) );
			_scrim.Style.Display = DisplayMode.None;
		}

		_avatarWrap.Style.Width = Length.Pixels( avatar );
		_avatarWrap.Style.Height = Length.Pixels( avatar );
		_avatarWrap.Style.MarginRight = Length.Pixels( MathF.Round( GapAvatar * scale ) );

		_name.Style.FontSize = Length.Pixels( MathF.Round( 13f * scale ) );

		var canvasW = isFull ? VoiceVisualizerBitmapRenderer.FullCanvasWidth : VoiceVisualizerBitmapRenderer.InlineCanvasWidth;
		var canvasH = isFull ? VoiceVisualizerBitmapRenderer.FullCanvasHeight : VoiceVisualizerBitmapRenderer.InlineCanvasHeight;
		return _renderer.EnsureCanvas( canvasW, canvasH );
	}

	public void Dispose()
	{
		_renderer.Dispose();
	}
}
