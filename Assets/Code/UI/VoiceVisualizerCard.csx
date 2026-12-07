/// <summary>
/// One pooled speaker row on the voice visualizer HUD matching Sandbox's built-in voice row dimensions
/// (<c>230x38px</c> with a <c>26px</c> Steam avatar), styled with Superuser's dark neutral surface (<c>#121316</c> and
/// subtle hairline outline, sharp corners) and a symmetrical halftone dot-matrix waveform on the right.
/// Styled in code so clients joining an editor-hosted game render identically without external stylesheets.
/// </summary>
public sealed class VoiceVisualizerCard
{
	public const float BaseCardWidth = 230f;
	public const float BaseCardHeight = 38f;
	public const float BaseAvatarSize = 26f;
	public const float BaseWellWidth = 104f;
	public const float BaseWellHeight = 30f; // Exact 260:75 aspect ratio -> perfect circles, zero stretching
	const float BasePadX = 4f;
	const float BasePadY = 3f;
	const float BaseGapAvatar = 7f;
	const float BaseGapWell = 6f;

	Sandbox.UI.Panel _card;
	Sandbox.UI.Panel _avatarWrap;
	Sandbox.UI.Image _avatarImage;
	Sandbox.UI.Label _name;
	Sandbox.UI.Panel _well;
	Sandbox.UI.Image _canvas;

	VoiceVisualizerWaveform _waveform = new VoiceVisualizerWaveform();
	VoiceVisualizerBitmapRenderer _renderer = new VoiceVisualizerBitmapRenderer();

	ulong _assignedSteamId;
	bool _assignedDemo;
	string _loadedAvatarId = "";
	string _lastName = "";
	bool _visible;
	bool _avatarShown = true;
	float _appliedScale = -1f;

	public VoiceVisualizerCard( Sandbox.UI.Panel parent )
	{
		_card = parent.AddChild<Sandbox.UI.Panel>();
		_card.Style.FlexDirection = FlexDirection.Row;
		_card.Style.AlignItems = Align.Center;
		_card.Style.FlexShrink = 0f;
		_card.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWindow();
		_card.Style.BorderWidth = Length.Pixels( 1f );
		_card.Style.BorderColor = VoiceVisualizerPalette.LineOutline();
		_card.Style.PointerEvents = PointerEvents.None;
		_card.Style.Display = DisplayMode.None;

		_avatarWrap = _card.AddChild<Sandbox.UI.Panel>();
		_avatarWrap.Style.FlexShrink = 0f;
		_avatarWrap.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceAvatarWell();
		_avatarWrap.Style.Overflow = OverflowMode.Hidden;

		_avatarImage = _avatarWrap.AddChild<Sandbox.UI.Image>();
		_avatarImage.Style.Width = Length.Percent( 100f );
		_avatarImage.Style.Height = Length.Percent( 100f );
		_avatarImage.Style.PointerEvents = PointerEvents.None;

		_name = _card.AddChild( new Sandbox.UI.Label( "" ) );
		_name.Style.FlexGrow = 1f;
		_name.Style.FlexShrink = 1f;
		_name.Style.MinWidth = Length.Pixels( 0f );
		_name.Style.FontFamily = "Gothic A1";
		_name.Style.FontWeight = 500;
		_name.Style.FontColor = VoiceVisualizerPalette.TextPrimary();
		_name.Style.WhiteSpace = WhiteSpace.NoWrap;
		_name.Style.Overflow = OverflowMode.Hidden;
		_name.Style.TextOverflow = TextOverflow.Ellipsis;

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

		ApplyScale( VoiceVisualizerConfig.DefaultScale );
	}

	/// <summary>Updates the row's speaker identity, advances its waveform, and optionally redraws its dot-matrix bitmap.</summary>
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
		UpdateSpeakerInfo( sample, config.ShowAvatars );

		_waveform.Update( sample.Amplitude, sample.Visemes, config.Sensitivity, dt, config.Columns );

		if ( redraw )
		{
			_renderer.Render( _waveform, config.Columns, config.HalfRows );
		}
	}

	/// <summary>Hides this pooled row when no speaker occupies it.</summary>
	public void Hide()
	{
		if ( !_visible ) return;
		_visible = false;
		_assignedSteamId = 0UL;
		_assignedDemo = false;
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
			var idText = sample.SteamId != 0UL ? sample.SteamId.ToString() : "";
			if ( idText != _loadedAvatarId )
			{
				_loadedAvatarId = idText;
				if ( idText == "" )
				{
					_avatarImage.Texture = null;
				}
				else
				{
					_avatarImage.SetTexture( "avatar:" + idText );
				}
			}
		}

		if ( sample.DisplayName != _lastName )
		{
			_lastName = sample.DisplayName;
			_name.Text = sample.DisplayName;
		}
	}

	void ApplyScale( float scale )
	{
		if ( MathF.Abs( scale - _appliedScale ) < 0.005f ) return;
		_appliedScale = scale;

		var cardW = MathF.Round( BaseCardWidth * scale );
		var cardH = MathF.Round( BaseCardHeight * scale );
		var padX = MathF.Round( BasePadX * scale );
		var padY = MathF.Round( BasePadY * scale );
		var avatar = MathF.Round( BaseAvatarSize * scale );
		var wellW = MathF.Round( BaseWellWidth * scale );
		var wellH = MathF.Round( BaseWellHeight * scale );
		var gapAvatar = MathF.Round( BaseGapAvatar * scale );
		var gapWell = MathF.Round( BaseGapWell * scale );

		_card.Style.Width = Length.Pixels( cardW );
		_card.Style.Height = Length.Pixels( cardH );
		_card.Style.PaddingLeft = Length.Pixels( padX );
		_card.Style.PaddingRight = Length.Pixels( padX );
		_card.Style.PaddingTop = Length.Pixels( padY );
		_card.Style.PaddingBottom = Length.Pixels( padY );

		_avatarWrap.Style.Width = Length.Pixels( avatar );
		_avatarWrap.Style.Height = Length.Pixels( avatar );
		_avatarWrap.Style.MarginRight = Length.Pixels( gapAvatar );

		_name.Style.FontSize = Length.Pixels( MathF.Round( 13f * scale ) );

		_well.Style.Width = Length.Pixels( wellW );
		_well.Style.Height = Length.Pixels( wellH );
		_well.Style.MarginLeft = Length.Pixels( gapWell );
	}

	public void Dispose()
	{
		_renderer.Dispose();
	}
}
