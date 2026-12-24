/// <summary>
/// One speaker's row on the HUD, the size of Sandbox's own voice row. <c>inline</c>: avatar, name and the picture in a
/// well on the right. <c>full</c>: the picture across the whole card, under the avatar and name and a dark fade; the
/// avatar and name keep their place, so switching never moves anything. The frame around the avatar lights up in the
/// colour of the voice. Styled in code, so players who join a game hosted from the editor see the same.
/// </summary>
public sealed class VoiceVisualizerCard
{
	const float PadX = 4f;
	const float GapAvatar = 7f;
	const float GapWell = 6f;
	const float EnterSeconds = 0.14f;
	const float SlidePixels = 8f;
	const string FullFade = "linear-gradient( to right, rgba( 12, 13, 16, 0.94 ) 0%, rgba( 12, 13, 16, 0.8 ) 34%, rgba( 12, 13, 16, 0.35 ) 52%, rgba( 12, 13, 16, 0 ) 68% )";

	Sandbox.UI.Panel _card;
	Sandbox.UI.Panel _well;
	Sandbox.UI.Panel _fade;
	Sandbox.UI.Panel _avatar;
	Sandbox.UI.Image _picture;
	Sandbox.UI.Label _name;
	VoiceVisualizerCanvas _canvas;
	VoiceVisualizerWaveform _voice = new VoiceVisualizerWaveform();
	VoiceVisualizerWorldBar _worldBar;

	string _style = "";
	string _tint = "";
	Color _color;
	string _format = "";
	float _scale;
	string _steamId;
	string _shownName;
	bool _avatarShown = true;
	bool _shown;
	float _sinceDrawn;
	float _entered;
	float _opacity = -1f;
	int _slide = int.MinValue;
	int _lit = -1;

	public VoiceVisualizerWaveform Voice => _voice;

	/// <summary>A speaker is using this card.</summary>
	public bool Taken => _shown;

	public VoiceVisualizerCard( Sandbox.UI.Panel parent )
	{
		_card = parent.AddChild<Sandbox.UI.Panel>();
		_card.Style.Position = PositionMode.Relative;
		_card.Style.FlexShrink = 0f;
		_card.Style.AlignItems = Align.Center;
		_card.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWindow();
		_card.Style.BorderWidth = Length.Pixels( 1f );
		_card.Style.BorderColor = VoiceVisualizerPalette.LineOutline();
		_card.Style.Set( "border-radius", "2px" );
		_card.Style.Overflow = OverflowMode.Hidden;
		_card.Style.PointerEvents = PointerEvents.None;
		_card.Style.Display = DisplayMode.None;

		// The well first, so the full format can lay the fade and the name over it. Inline runs right to left
		_well = _card.AddChild<Sandbox.UI.Panel>();
		_well.Style.FlexShrink = 0f;
		_well.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWell();
		_well.Style.Overflow = OverflowMode.Hidden;
		_canvas = new VoiceVisualizerCanvas( _well );

		_fade = _card.AddChild<Sandbox.UI.Panel>();
		_fade.Style.Position = PositionMode.Absolute;
		_fade.Style.Left = Length.Pixels( 0f );
		_fade.Style.Top = Length.Pixels( 0f );
		_fade.Style.Width = Length.Percent( 100f );
		_fade.Style.Height = Length.Percent( 100f );
		_fade.Style.Set( "background-image", FullFade );

		var header = _card.AddChild<Sandbox.UI.Panel>();
		header.Style.FlexDirection = FlexDirection.Row;
		header.Style.AlignItems = Align.Center;
		header.Style.FlexGrow = 1f;
		header.Style.FlexShrink = 1f;
		header.Style.MinWidth = Length.Pixels( 0f );

		_avatar = header.AddChild<Sandbox.UI.Panel>();
		_avatar.Style.FlexShrink = 0f;
		_avatar.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceAvatarWell();
		_avatar.Style.BorderWidth = Length.Pixels( 1f );
		_avatar.Style.Overflow = OverflowMode.Hidden;
		_picture = _avatar.AddChild<Sandbox.UI.Image>();
		_picture.Style.Width = Length.Percent( 100f );
		_picture.Style.Height = Length.Percent( 100f );
		_picture.Style.BackgroundSizeX = Length.Percent( 100f );
		_picture.Style.BackgroundSizeY = Length.Percent( 100f );

		_name = header.AddChild( new Sandbox.UI.Label( "" ) );
		// A name is text, never a translation token
		_name.Tokenize = false;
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
	}

	/// <summary>
	/// Shows <paramref name="speaker"/> as <paramref name="config"/> says, <paramref name="dt"/> seconds after the last
	/// call. Moves the voice and draws only every <paramref name="interval"/> seconds; <paramref name="stagger"/> (0 to 1)
	/// spreads the drawing of several cards over the frames in between.
	/// </summary>
	public void Show( VoiceVisualizerSpeaker speaker, VoiceVisualizerConfig config, float dt, float interval, float stagger, bool bloom, bool rightSide )
	{
		var first = !_shown;
		if ( first )
		{
			_shown = true;
			_voice.Reset();
			_entered = config.SmoothMotion ? 0f : 1f;
			_card.Style.Display = DisplayMode.Flex;
		}

		var fresh = Arrange( config );
		ShowName( speaker, config.ShowAvatars );

		_sinceDrawn += dt;
		if ( first || fresh || _sinceDrawn >= interval )
		{
			Draw( speaker, config, first ? dt : _sinceDrawn, bloom );
			_sinceDrawn = first ? interval * stagger : _sinceDrawn >= interval * 2f ? 0f : MathF.Max( 0f, _sinceDrawn - interval );
			Light( config, speaker.MicOpen );
		}

		Move( config.SmoothMotion, speaker.Fade, dt, rightSide );
	}

	void Draw( VoiceVisualizerSpeaker speaker, VoiceVisualizerConfig config, float dt, bool bloom )
	{
		if ( config.Style != _style || config.Tint != _tint )
		{
			_style = config.Style;
			_tint = config.Tint;
			var hex = VoiceVisualizerPalette.IsHex( _tint ) ? _tint : VoiceVisualizerPalette.NamedTint( _tint );
			_color = hex != "" ? VoiceVisualizerPalette.FromHex( hex ) : VoiceVisualizerPalette.Stops( VoiceVisualizerPalette.Main( _style ) )[0];
			_lit = -1;
		}

		var columns = _canvas.Arrange( _style, config, config.Format == VoiceVisualizerConfig.FormatFull );
		_voice.Update( speaker.Amplitude, speaker.Visemes, speaker.Laughter, speaker.Size, speaker.Pan, config.Sensitivity, dt,
			columns, VoiceVisualizerStyles.IsSpectrum( _style ), config.PhoneticVisemes );
		_canvas.Draw( _voice, _style, _tint, bloom );
	}

	/// <summary>The bar over the speaker's head, <paramref name="at"/> interface pixels; made when first needed.</summary>
	public void ShowWorldBar( Sandbox.UI.Panel layer, Vector2 at, VoiceVisualizerSpeaker speaker, float scale )
	{
		if ( _voice.PeakLevel < VoiceVisualizerWaveform.Visible )
		{
			HideWorldBar();
			return;
		}

		if ( _worldBar is null ) _worldBar = new VoiceVisualizerWorldBar( layer, _canvas );
		_worldBar.Show( at, speaker, _canvas, scale );
	}

	public void HideWorldBar()
	{
		if ( _worldBar is not null ) _worldBar.Hide();
	}

	/// <summary>Frees the card for another speaker.</summary>
	public void Hide()
	{
		if ( !_shown ) return;
		_shown = false;
		_card.Style.Display = DisplayMode.None;
		HideWorldBar();
	}

	void ShowName( VoiceVisualizerSpeaker speaker, bool avatar )
	{
		if ( avatar != _avatarShown )
		{
			_avatarShown = avatar;
			_avatar.Style.Display = avatar ? DisplayMode.Flex : DisplayMode.None;
		}

		if ( avatar && speaker.SteamId != _steamId )
		{
			_steamId = speaker.SteamId;
			if ( _steamId == "" ) _picture.Texture = null;
			else _picture.SetTexture( "avatar:" + _steamId );
		}

		if ( speaker.Name == _shownName ) return;
		_shownName = speaker.Name;
		_name.Text = _shownName;
	}

	// The card's edge and the avatar's frame follow the voice in 16 steps, so they restyle only when it shows
	void Light( VoiceVisualizerConfig config, bool micOpen )
	{
		var step = config.SmoothMotion ? (int)MathF.Round( _voice.Loudness * 16f ) : 0;
		if ( step == 0 && micOpen ) step = 17;
		if ( step == _lit ) return;
		_lit = step;
		if ( step == 17 )
		{
			// Holding push to talk before a word: only the avatar's frame says the microphone is open
			_card.Style.BorderColor = VoiceVisualizerPalette.LineOutline();
			_avatar.Style.BorderColor = VoiceVisualizerPalette.MicOpen();
			return;
		}

		var share = step / 16f;
		_card.Style.BorderColor = new Color( 1f, 1f, 1f, 0.09f + share * 0.13f );
		_avatar.Style.BorderColor = VoiceVisualizerPalette.WithAlpha( VoiceVisualizerPalette.Blend( Color.White, _color, MathF.Min( 1f, share * 3f ) ), 0.12f + share * 0.88f );
	}

	void Move( bool smooth, float fade, float dt, bool rightSide )
	{
		if ( _entered < 1f ) _entered = MathF.Min( 1f, _entered + dt / EnterSeconds );
		var left = 1f - _entered;
		var eased = 1f - left * left * left;
		var opacity = smooth ? eased * fade : 1f;
		if ( MathF.Abs( opacity - _opacity ) > 0.015f || (opacity == 1f && _opacity != 1f) )
		{
			_opacity = opacity;
			_card.Style.Opacity = opacity;
		}

		var slide = smooth ? (int)MathF.Round( (1f - eased) * SlidePixels * 4f ) : 0;
		if ( !rightSide ) slide = -slide;
		if ( slide == _slide ) return;
		_slide = slide;
		_card.Style.Set( "transform", slide == 0 ? "none" : $"translateX( {slide * 0.25f:0.##}px )" );
	}

	// Lays the card out for its format and size. True when that made an empty canvas
	bool Arrange( VoiceVisualizerConfig config )
	{
		var full = config.Format == VoiceVisualizerConfig.FormatFull;
		var scale = config.Scale;
		if ( config.Format != _format || scale != _scale )
		{
			_format = config.Format;
			_scale = scale;
			_card.Style.Width = Length.Pixels( MathF.Round( VoiceVisualizerCardSize.Width * scale ) );
			_card.Style.Height = Length.Pixels( MathF.Round( VoiceVisualizerCardSize.Height * scale ) );
			_card.Style.PaddingLeft = Length.Pixels( MathF.Round( PadX * scale ) );
			_card.Style.PaddingRight = Length.Pixels( MathF.Round( PadX * scale ) );
			_card.Style.FlexDirection = full ? FlexDirection.Row : FlexDirection.RowReverse;
			_fade.Style.Display = full ? DisplayMode.Flex : DisplayMode.None;
			_well.Style.Position = full ? PositionMode.Absolute : PositionMode.Relative;
			_well.Style.Left = Length.Pixels( 0f );
			_well.Style.Top = Length.Pixels( 0f );
			_well.Style.Width = full ? Length.Percent( 100f ) : Length.Pixels( MathF.Round( VoiceVisualizerCardSize.InlineWellWidth * scale ) );
			_well.Style.Height = full ? Length.Percent( 100f ) : Length.Pixels( MathF.Round( VoiceVisualizerCardSize.InlineWellHeight * scale ) );
			_well.Style.MarginLeft = Length.Pixels( full ? 0f : MathF.Round( GapWell * scale ) );

			var avatar = Length.Pixels( MathF.Round( VoiceVisualizerCardSize.Avatar * scale ) );
			_avatar.Style.Width = avatar;
			_avatar.Style.Height = avatar;
			_avatar.Style.MarginRight = Length.Pixels( MathF.Round( GapAvatar * scale ) );
			_name.Style.FontSize = Length.Pixels( MathF.Round( 13f * scale ) );
		}

		// Inside the card's 1px border when it fills the card
		return full
			? _canvas.Fit( MathF.Round( VoiceVisualizerCardSize.Width * scale ) - 2f, MathF.Round( VoiceVisualizerCardSize.Height * scale ) - 2f, _card.ScaleToScreen )
			: _canvas.Fit( MathF.Round( VoiceVisualizerCardSize.InlineWellWidth * scale ), MathF.Round( VoiceVisualizerCardSize.InlineWellHeight * scale ), _card.ScaleToScreen );
	}

	public void Dispose()
	{
		_canvas.Dispose();
	}
}
