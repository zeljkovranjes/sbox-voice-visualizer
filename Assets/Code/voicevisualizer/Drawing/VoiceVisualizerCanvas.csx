/// <summary>
/// The picture of one voice inside a panel. Drawn at the size it has on the screen, so nothing is painted that the screen
/// then shrinks away, and uploaded as one small texture. Under it lies the bloom: the same picture at a quarter of the
/// size, softened, which the graphics card stretches back. A silent picture is cleared once and then costs nothing.
/// </summary>
public sealed class VoiceVisualizerCanvas
{
	// Canvas pixels per interface pixel at most: above this (over 1620 lines) the graphics card enlarges the picture
	const float MostDetail = 1.5f;
	const int BloomShrink = 4;
	const float BloomBlur = 1.1f;
	const float BloomOpacity = 0.8f;

	/// <summary>The share of a full card the compact styles leave free for the avatar and name.</summary>
	const float NameShare = 0.42f;

	Sandbox.UI.Image _bloom;
	Sandbox.UI.Image _sharp;
	// The same picture again over the speaker's head
	Sandbox.UI.Image _mirrorBloom;
	Sandbox.UI.Image _mirror;
	Texture _bloomTexture;
	Texture _texture;
	bool _bloomShown;
	bool _blank = true;
	VoiceVisualizerFrame _frame = new VoiceVisualizerFrame();
	VoiceVisualizerBarPainter _bars = new VoiceVisualizerBarPainter();
	VoiceVisualizerCurvePainter _curves = new VoiceVisualizerCurvePainter();

	/// <summary>The share of the width left empty on the left, for the name.</summary>
	public float Clear => _frame.Left / (float)Math.Max( 1, _frame.Width );
	public int Width => _frame.Width;
	public int Height => _frame.Height;

	public VoiceVisualizerCanvas( Sandbox.UI.Panel parent )
	{
		_bloom = Layer( parent );
		_bloom.Style.Display = DisplayMode.None;
		_bloom.Style.Opacity = BloomOpacity;
		_sharp = Layer( parent );
	}

	/// <summary>Shows the same picture in another panel too, at no cost to draw.</summary>
	public void Mirror( Sandbox.UI.Panel parent )
	{
		_mirrorBloom = Layer( parent );
		_mirrorBloom.Texture = _bloomTexture;
		_mirrorBloom.Style.Opacity = BloomOpacity;
		_mirrorBloom.Style.Display = _bloomShown ? DisplayMode.Flex : DisplayMode.None;
		_mirror = Layer( parent );
		_mirror.Texture = _texture;
	}

	static Sandbox.UI.Image Layer( Sandbox.UI.Panel parent )
	{
		var layer = parent.AddChild<Sandbox.UI.Image>();
		layer.Style.Position = PositionMode.Absolute;
		layer.Style.Left = Length.Pixels( 0f );
		layer.Style.Top = Length.Pixels( 0f );
		layer.Style.Width = Length.Percent( 100f );
		layer.Style.Height = Length.Percent( 100f );
		layer.Style.BackgroundSizeX = Length.Percent( 100f );
		layer.Style.BackgroundSizeY = Length.Percent( 100f );
		layer.Style.BackgroundRepeat = BackgroundRepeat.Clamp;
		layer.Style.PointerEvents = PointerEvents.None;
		return layer;
	}

	/// <summary>
	/// Fits the canvas to <paramref name="width"/> x <paramref name="height"/> interface pixels on a screen with
	/// <paramref name="screenScale"/> pixels each. True when that made a new, empty one.
	/// </summary>
	public bool Fit( float width, float height, float screenScale )
	{
		var pixel = Math.Clamp( screenScale, 0.5f, MostDetail );
		var w = Math.Max( 16, (int)MathF.Round( width * pixel ) );
		var h = Math.Max( 8, (int)MathF.Round( height * pixel ) );
		if ( _texture is not null && w == Width && h == Height ) return false;

		Dispose();
		_frame.Bitmap = new Bitmap( w, h );
		_frame.Width = w;
		_frame.Height = h;
		_frame.Pixel = h / height;
		_texture = _frame.Bitmap.ToTexture( false );
		_sharp.Texture = _texture;
		if ( _mirror is not null ) _mirror.Texture = _texture;
		_blank = true;
		return true;
	}

	/// <summary>
	/// Lays the canvas out for a style and returns the columns the waveform needs. <paramref name="besideName"/>: on a
	/// full card, where the compact styles keep to the right.
	/// </summary>
	public int Arrange( string style, VoiceVisualizerConfig config, bool besideName )
	{
		_frame.BesideName = besideName;
		_frame.Left = besideName && VoiceVisualizerStyles.KeepsClearOfName( style ) ? (int)(Width * NameShare) : 0;
		_frame.Pitch = VoiceVisualizerGrid.Pitch( style, Width, Height, config.Columns, config.Rows, _frame.Pixel );
		_frame.Columns = VoiceVisualizerGrid.Columns( Width - _frame.Left, _frame.Pitch, _frame.Pixel );
		_frame.Peaks = config.PeakHold;
		return _frame.Columns;
	}

	/// <summary>Draws <paramref name="voice"/>, updated with the columns <see cref="Arrange"/> gave.</summary>
	public void Draw( VoiceVisualizerWaveform voice, string style, string tint, bool bloom )
	{
		if ( _texture is null ) return;
		var silent = voice.IsSilent;
		if ( silent && _blank ) return;

		var bitmap = _frame.Bitmap;
		bitmap.Clear( Color.Transparent );
		if ( !silent )
		{
			_frame.Voice = voice;
			_frame.Ink.Mix( style, tint, _frame.Columns );
			Paint( style );
		}

		_blank = silent;
		_texture.Update( bitmap );
		ShowBloom( bloom && !silent );
	}

	void Paint( string style )
	{
		if ( VoiceVisualizerStyles.IsHalftone( style ) ) VoiceVisualizerDotPainter.Halftone( _frame );
		else if ( style == VoiceVisualizerStyles.Dots ) VoiceVisualizerDotPainter.Waves( _frame );
		else if ( style == VoiceVisualizerStyles.Bars ) _bars.Bars( _frame );
		else if ( style == VoiceVisualizerStyles.Led ) _bars.Led( _frame );
		else if ( style == VoiceVisualizerStyles.Glow ) _bars.Glow( _frame );
		else if ( style == VoiceVisualizerStyles.Needles ) _bars.Needles( _frame );
		else if ( style == VoiceVisualizerStyles.Scroll ) _bars.Scroll( _frame );
		else if ( style == VoiceVisualizerStyles.Vu ) _bars.Vu( _frame );
		else if ( style == VoiceVisualizerStyles.Ribbon ) _curves.Ribbon( _frame );
		else if ( style == VoiceVisualizerStyles.Bloom ) _curves.Bloom( _frame );
		else if ( style == VoiceVisualizerStyles.Strings ) _curves.Strings( _frame );
		else if ( style == VoiceVisualizerStyles.Lens ) _curves.LineLens( _frame );
		else if ( style == VoiceVisualizerStyles.Hills ) _curves.Hills( _frame );
		else if ( style == VoiceVisualizerStyles.Tide ) _curves.Tide( _frame );
		else if ( style == VoiceVisualizerStyles.Peaks ) _curves.Peaks( _frame, false );
		else if ( style == VoiceVisualizerStyles.Skyline ) _curves.Peaks( _frame, true );
		else if ( style == VoiceVisualizerStyles.Helix ) _curves.Helix( _frame );
		else if ( style == VoiceVisualizerStyles.Contour ) _curves.Contour( _frame );
		else if ( style == VoiceVisualizerStyles.Scope ) _curves.Scope( _frame );
		else _curves.Phase( _frame );
	}

	void ShowBloom( bool show )
	{
		if ( show )
		{
			var small = _frame.Bitmap.Resize( Math.Max( 4, Width / BloomShrink ), Math.Max( 4, Height / BloomShrink ), true );
			small.Blur( BloomBlur, true );
			if ( _bloomTexture is null )
			{
				_bloomTexture = small.ToTexture( false );
				_bloom.Texture = _bloomTexture;
				if ( _mirrorBloom is not null ) _mirrorBloom.Texture = _bloomTexture;
			}
			else _bloomTexture.Update( small );
			small.Dispose();
		}

		if ( show == _bloomShown ) return;
		_bloomShown = show;
		_bloom.Style.Display = show ? DisplayMode.Flex : DisplayMode.None;
		if ( _mirrorBloom is not null ) _mirrorBloom.Style.Display = show ? DisplayMode.Flex : DisplayMode.None;
	}

	public void Dispose()
	{
		if ( _frame.Bitmap is not null ) _frame.Bitmap.Dispose();
		if ( _texture is not null ) _texture.Dispose();
		if ( _bloomTexture is not null ) _bloomTexture.Dispose();
		_frame.Bitmap = null;
		_texture = null;
		_bloomTexture = null;
	}
}
