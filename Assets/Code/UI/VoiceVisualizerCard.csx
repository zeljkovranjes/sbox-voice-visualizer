/// <summary>
/// One pooled speaker row on the voice visualizer HUD supporting two formats:
/// <list type="bullet">
/// <item><c>inline</c>: exact Sandbox <c>230x38px</c> row with a <c>26px</c> Steam avatar, clipped name, and a
/// <c>104x30px</c> visualizer well flush right.</item>
/// <item><c>stacked</c>: full-width visualizer card (<c>230x68px</c>) with a compact <c>18px</c> avatar+name header
/// above a full-width <c>220x38px</c> visualizer well spanning the entire card.</item>
/// </list>
/// Includes smooth enter/exit motion and voice-reactive border and avatar ring framing.
/// Styled in code so clients joining an editor-hosted game render identically without external stylesheets.
/// </summary>
public sealed class VoiceVisualizerCard
{
	public const float BaseCardWidth = 230f;
	public const float InlineCardHeight = 38f;
	public const float InlineAvatarSize = 26f;
	public const float InlineWellWidth = 104f;
	public const float InlineWellHeight = 30f;

	public const float StackedCardHeight = 68f;
	public const float StackedHeaderHeight = 18f;
	public const float StackedAvatarSize = 18f;
	public const float StackedWellWidth = 220f;
	public const float StackedWellHeight = 38f;

	const float BasePadX = 4f;
	const float InlinePadY = 3f;
	const float StackedPadY = 4f;
	const float InlineGapAvatar = 7f;
	const float StackedGapAvatar = 6f;
	const float InlineGapWell = 6f;
	const float StackedGapWell = 4f;
	const float EnterDurationSeconds = 0.14f;
	const float SlideDistancePx = 8f;

	Sandbox.UI.Panel _card;
	Sandbox.UI.Panel _header;
	Sandbox.UI.Panel _avatarWrap;
	Sandbox.UI.Image _avatarImage;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _badge;
	Sandbox.UI.Panel _well;
	Sandbox.UI.Image _canvas;

	VoiceVisualizerWaveform _waveform = new VoiceVisualizerWaveform();
	VoiceVisualizerBitmapRenderer _renderer = new VoiceVisualizerBitmapRenderer(
		VoiceVisualizerBitmapRenderer.InlineCanvasWidth,
		VoiceVisualizerBitmapRenderer.InlineCanvasHeight );

	ulong _assignedSteamId;
	bool _assignedDemo;
	string _loadedAvatarId = "";
	string _lastName = "";
	string _lastBadge = "";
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

		_badge = _header.AddChild( new Sandbox.UI.Label( "" ) );
		_badge.Style.FlexShrink = 0f;
		_badge.Style.FontFamily = "Roboto Mono";
		_badge.Style.FontColor = VoiceVisualizerPalette.TextSecondary();
		_badge.Style.TextTransform = TextTransform.Uppercase;
		_badge.Style.LetterSpacing = Length.Pixels( 0.8f );
		_badge.Style.MarginLeft = Length.Pixels( 6f );
		_badge.Style.WhiteSpace = WhiteSpace.NoWrap;
		_badge.Style.Display = DisplayMode.None;

		_well = _card.AddChild<Sandbox.UI.Panel>();
		_well.Style.FlexShrink = 0f;
		_well.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWell();
		_well.Style.AlignItems = Align.Center;
		_well.Style.JustifyContent = Justify.Center;

		_canvas = _well.AddChild<Sandbox.UI.Image>();
		_canvas.Texture = _renderer.Texture;
		_canvas.Style.Width = Length.Percent( 100f );
		_canvas.Style.Height = Length.Percent( 100f );
		_canvas.Style.PointerEvents = PointerEvents.None;

		ApplyLayout( VoiceVisualizerConfig.FormatInline, VoiceVisualizerConfig.DefaultScale );
	}

	/// <summary>Updates identity, layout, motion, waveform, and bitmap for one active speaker.</summary>
	public void UpdateSpeaker(
		VoiceVisualizerSpeakerSample sample,
		VoiceVisualizerConfig config,
		float dt,
		float now,
		bool isRightCorner,
		bool redraw )
	{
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
		var isStacked = format == VoiceVisualizerConfig.FormatStacked;
		var canvasChanged = ApplyLayout( format, config.Scale );
		if ( canvasChanged ) _canvas.Texture = _renderer.Texture;

		UpdateSpeakerInfo( sample, config.ShowAvatars, isStacked, config.MicFeedback );

		var isBars = VoiceVisualizerConfig.NormalizeStyle( config.Style ) == VoiceVisualizerConfig.StyleBars;
		var effectiveCols = isBars
			? (isStacked ? VoiceVisualizerConfig.ClampColumns( Math.Max( config.Columns, 38 ) ) : config.Columns)
			: VoiceVisualizerDotLayout.EffectiveColumns( _renderer.Width, _renderer.Height, config.Columns, config.HalfRows, 2.5f, isStacked );

		_waveform.Update(
			sample.Amplitude,
			sample.Visemes,
			sample.LaughterScore,
			sample.DistanceGain,
			sample.StereoPan,
			config.Sensitivity,
			dt,
			effectiveCols,
			config.PhoneticVisemes,
			config.LaughterShimmer,
			config.SpatialAudio,
			config.PeakHold );

		var micLiveSilent = config.MicFeedback && sample.IsLocal && sample.IsRecording && _waveform.PeakLevel < VoiceVisualizerDotLayout.ActiveThreshold;

		UpdateMotionAndFraming( sample, config, dt, isRightCorner, micLiveSilent );

		if ( redraw || canvasChanged || newlyShown )
		{
			_renderer.Render( _waveform, config.Style, effectiveCols, config.HalfRows, config.PeakHold, micLiveSilent, now );
		}
	}

	/// <summary>Hides this pooled row when no speaker occupies it.</summary>
	public void Hide()
	{
		if ( !_visible ) return;
		_visible = false;
		_assignedSteamId = 0UL;
		_assignedDemo = false;
		_enterProgress = 0f;
		_waveform.Reset();
		_card.Style.Display = DisplayMode.None;
	}

	void UpdateSpeakerInfo( VoiceVisualizerSpeakerSample sample, bool showAvatars, bool isStacked, bool micFeedback )
	{
		var wantAvatar = showAvatars;
		if ( wantAvatar != _avatarShown )
		{
			_avatarShown = wantAvatar;
			_avatarWrap.Style.Display = wantAvatar ? DisplayMode.Flex : DisplayMode.None;
		}

		if ( wantAvatar )
		{
			var idText = sample.SteamId != 0UL ? sample.SteamId.ToString() : "";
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

		var badge = "";
		if ( isStacked )
		{
			if ( sample.IsDemo ) badge = "DEMO";
			else if ( sample.IsLocal && sample.IsRecording && micFeedback ) badge = "LIVE";
			else if ( sample.IsLocal ) badge = "YOU";
		}

		if ( badge != _lastBadge )
		{
			_lastBadge = badge;
			_badge.Text = badge;
			_badge.Style.Display = badge == "" ? DisplayMode.None : DisplayMode.Flex;
			_badge.Style.FontColor = badge == "LIVE"
				? VoiceVisualizerPalette.AccentLocalMic( 0.9f )
				: VoiceVisualizerPalette.TextSecondary();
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

		var isStacked = format == VoiceVisualizerConfig.FormatStacked;
		var cardW = MathF.Round( BaseCardWidth * scale );
		var cardH = MathF.Round( (isStacked ? StackedCardHeight : InlineCardHeight) * scale );
		var padX = MathF.Round( BasePadX * scale );
		var padY = MathF.Round( (isStacked ? StackedPadY : InlinePadY) * scale );
		var avatar = MathF.Round( (isStacked ? StackedAvatarSize : InlineAvatarSize) * scale );
		var wellW = MathF.Round( (isStacked ? StackedWellWidth : InlineWellWidth) * scale );
		var wellH = MathF.Round( (isStacked ? StackedWellHeight : InlineWellHeight) * scale );
		var gapAvatar = MathF.Round( (isStacked ? StackedGapAvatar : InlineGapAvatar) * scale );

		_card.Style.FlexDirection = isStacked ? FlexDirection.Column : FlexDirection.Row;
		_card.Style.AlignItems = isStacked ? Align.Stretch : Align.Center;
		_card.Style.Width = Length.Pixels( cardW );
		_card.Style.Height = Length.Pixels( cardH );
		_card.Style.PaddingLeft = Length.Pixels( padX );
		_card.Style.PaddingRight = Length.Pixels( padX );
		_card.Style.PaddingTop = Length.Pixels( padY );
		_card.Style.PaddingBottom = Length.Pixels( padY );

		if ( isStacked )
		{
			_header.Style.FlexGrow = 0f;
			_header.Style.FlexShrink = 0f;
			_header.Style.Width = Length.Percent( 100f );
			_header.Style.Height = Length.Pixels( MathF.Round( StackedHeaderHeight * scale ) );
			_well.Style.MarginLeft = Length.Pixels( 0f );
			_well.Style.MarginTop = Length.Pixels( MathF.Round( StackedGapWell * scale ) );
		}
		else
		{
			_header.Style.FlexGrow = 1f;
			_header.Style.FlexShrink = 1f;
			_header.Style.Width = null;
			_header.Style.Height = null;
			_well.Style.MarginLeft = Length.Pixels( MathF.Round( InlineGapWell * scale ) );
			_well.Style.MarginTop = Length.Pixels( 0f );
		}

		_avatarWrap.Style.Width = Length.Pixels( avatar );
		_avatarWrap.Style.Height = Length.Pixels( avatar );
		_avatarWrap.Style.MarginRight = Length.Pixels( gapAvatar );

		_name.Style.FontSize = Length.Pixels( MathF.Round( (isStacked ? 12f : 13f) * scale ) );
		_badge.Style.FontSize = Length.Pixels( MathF.Round( 9.5f * scale ) );

		_well.Style.Width = Length.Pixels( wellW );
		_well.Style.Height = Length.Pixels( wellH );

		var canvasW = isStacked ? VoiceVisualizerBitmapRenderer.StackedCanvasWidth : VoiceVisualizerBitmapRenderer.InlineCanvasWidth;
		var canvasH = isStacked ? VoiceVisualizerBitmapRenderer.StackedCanvasHeight : VoiceVisualizerBitmapRenderer.InlineCanvasHeight;
		return _renderer.EnsureCanvas( canvasW, canvasH );
	}

	public void Dispose()
	{
		_renderer.Dispose();
	}
}
