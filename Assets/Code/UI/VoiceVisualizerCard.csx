/// <summary>
/// One pooled speaker card on the voice visualizer HUD: Superuser's dark neutral surface (<c>#121316</c> with subtle
/// hairline outline, sharp corners), a 20px square Steam avatar, clipped speaker name, and the symmetrical halftone
/// dot-matrix waveform image matching the vibrant pink-orange-yellow-lime-aqua gradient.
/// Styled in code so clients joining an editor-hosted game render identically without external stylesheets.
/// </summary>
public sealed class VoiceVisualizerCard
{
	const float BaseWellWidth = 224f;
	const float BaseWellHeight = 78.4f; // Exact 320:112 aspect ratio -> perfect circles, zero stretching
	const float BaseCardPaddingX = 10f;
	const float BaseCardPaddingY = 8f;
	const float BaseAvatarSize = 20f;

	Sandbox.UI.Panel _card;
	Sandbox.UI.Panel _header;
	Sandbox.UI.Panel _avatar;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _badge;
	Sandbox.UI.Panel _well;
	Sandbox.UI.Image _canvas;

	VoiceVisualizerWaveform _waveform = new VoiceVisualizerWaveform();
	VoiceVisualizerBitmapRenderer _renderer = new VoiceVisualizerBitmapRenderer();

	ulong _assignedSteamId;
	bool _assignedDemo;
	string _loadedAvatarId = "";
	string _lastName = "";
	string _lastBadge = "";
	bool _visible;
	bool _avatarShown = true;
	float _appliedScale = -1f;

	public VoiceVisualizerCard( Sandbox.UI.Panel parent )
	{
		_card = parent.AddChild<Sandbox.UI.Panel>();
		_card.Style.FlexDirection = FlexDirection.Column;
		_card.Style.FlexShrink = 0f;
		_card.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWindow();
		_card.Style.BorderWidth = Length.Pixels( 1f );
		_card.Style.BorderColor = VoiceVisualizerPalette.LineOutline();
		_card.Style.PointerEvents = PointerEvents.None;
		_card.Style.Display = DisplayMode.None;

		_header = _card.AddChild<Sandbox.UI.Panel>();
		_header.Style.FlexDirection = FlexDirection.Row;
		_header.Style.AlignItems = Align.Center;
		_header.Style.FlexShrink = 0f;

		_avatar = _header.AddChild<Sandbox.UI.Panel>();
		_avatar.Style.FlexShrink = 0f;
		_avatar.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceAvatarWell();
		_avatar.Style.BackgroundSize = Length.Cover;
		_avatar.Style.Set( "background-position", "center" );
		_avatar.Style.MarginRight = Length.Pixels( 8f );

		_name = _header.AddChild( new Sandbox.UI.Label( "" ) );
		_name.Style.FlexGrow = 1f;
		_name.Style.FlexShrink = 1f;
		_name.Style.MinWidth = Length.Pixels( 0f );
		_name.Style.FontFamily = "Gothic A1";
		_name.Style.FontColor = VoiceVisualizerPalette.TextPrimary();
		_name.Style.WhiteSpace = WhiteSpace.NoWrap;
		_name.Style.Overflow = OverflowMode.Hidden;
		_name.Style.TextOverflow = TextOverflow.Ellipsis;

		_badge = _header.AddChild( new Sandbox.UI.Label( "" ) );
		_badge.Style.FlexShrink = 0f;
		_badge.Style.FontFamily = "Roboto Mono";
		_badge.Style.FontColor = VoiceVisualizerPalette.TextSecondary();
		_badge.Style.TextTransform = TextTransform.Uppercase;
		_badge.Style.LetterSpacing = Length.Pixels( 1f );
		_badge.Style.MarginLeft = Length.Pixels( 8f );
		_badge.Style.WhiteSpace = WhiteSpace.NoWrap;
		_badge.Style.Display = DisplayMode.None;

		_well = _card.AddChild<Sandbox.UI.Panel>();
		_well.Style.FlexShrink = 0f;
		_well.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWell();
		_well.Style.AlignItems = Align.Center;
		_well.Style.JustifyContent = Justify.Center;
		_well.Style.MarginTop = Length.Pixels( 6f );

		_canvas = _well.AddChild<Sandbox.UI.Image>();
		_canvas.Texture = _renderer.Texture;
		_canvas.Style.Width = Length.Percent( 100f );
		_canvas.Style.Height = Length.Percent( 100f );
		_canvas.Style.PointerEvents = PointerEvents.None;

		ApplyScale( VoiceVisualizerConfig.DefaultScale );
	}

	/// <summary>Updates the card's speaker identity, advances its waveform, and optionally redraws its dot-matrix bitmap.</summary>
	public void UpdateSpeaker( VoiceVisualizerSpeakerSample sample, VoiceVisualizerConfig config, float dt, bool redraw )
	{
		if ( !_visible )
		{
			_visible = true;
			_card.Style.Display = DisplayMode.Flex;
		}

		// Reset smoothing buffers when this pooled slot switches to a different speaker
		if ( _assignedSteamId != sample.SteamId || _assignedDemo != sample.IsDemo )
		{
			_assignedSteamId = sample.SteamId;
			_assignedDemo = sample.IsDemo;
			_waveform.Reset();
		}

		ApplyScale( config.Scale );
		UpdateHeader( sample, config.ShowAvatars );

		_waveform.Update( sample.Amplitude, sample.Visemes, config.Sensitivity, dt, config.Columns );

		if ( redraw )
		{
			_renderer.Render( _waveform, config.Columns, config.HalfRows );
		}
	}

	/// <summary>Hides this pooled card when no speaker occupies it.</summary>
	public void Hide()
	{
		if ( !_visible ) return;
		_visible = false;
		_assignedSteamId = 0UL;
		_assignedDemo = false;
		_waveform.Reset();
		_card.Style.Display = DisplayMode.None;
	}

	void UpdateHeader( VoiceVisualizerSpeakerSample sample, bool showAvatars )
	{
		var wantAvatar = showAvatars && !sample.IsDemo && sample.SteamId != 0UL;
		if ( wantAvatar != _avatarShown )
		{
			_avatarShown = wantAvatar;
			_avatar.Style.Display = wantAvatar ? DisplayMode.Flex : DisplayMode.None;
		}

		if ( wantAvatar )
		{
			var idText = sample.SteamId.ToString();
			if ( idText != _loadedAvatarId )
			{
				_loadedAvatarId = idText;
				_avatar.Style.SetBackgroundImage( "avatar:" + idText );
			}
		}

		if ( sample.DisplayName != _lastName )
		{
			_lastName = sample.DisplayName;
			_name.Text = sample.DisplayName;
		}

		var badge = sample.IsDemo ? "DEMO" : sample.IsLocal ? "YOU" : "";
		if ( badge != _lastBadge )
		{
			_lastBadge = badge;
			_badge.Text = badge;
			_badge.Style.Display = badge == "" ? DisplayMode.None : DisplayMode.Flex;
		}
	}

	void ApplyScale( float scale )
	{
		if ( MathF.Abs( scale - _appliedScale ) < 0.005f ) return;
		_appliedScale = scale;

		var padX = MathF.Round( BaseCardPaddingX * scale );
		var padY = MathF.Round( BaseCardPaddingY * scale );
		var avatar = MathF.Round( BaseAvatarSize * scale );
		var wellW = MathF.Round( BaseWellWidth * scale );
		var wellH = MathF.Round( BaseWellHeight * scale );
		var cardW = wellW + padX * 2f;

		_card.Style.Width = Length.Pixels( cardW );
		_card.Style.PaddingLeft = Length.Pixels( padX );
		_card.Style.PaddingRight = Length.Pixels( padX );
		_card.Style.PaddingTop = Length.Pixels( padY );
		_card.Style.PaddingBottom = Length.Pixels( padY );

		_avatar.Style.Width = Length.Pixels( avatar );
		_avatar.Style.Height = Length.Pixels( avatar );
		_name.Style.FontSize = Length.Pixels( MathF.Round( 13f * scale ) );
		_badge.Style.FontSize = Length.Pixels( MathF.Round( 10f * scale ) );

		_well.Style.Width = Length.Pixels( wellW );
		_well.Style.Height = Length.Pixels( wellH );
	}

	public void Dispose()
	{
		_renderer.Dispose();
	}
}
