/// <summary>
/// Renders a <see cref="VoiceVisualizerWaveform"/> into a reusable <see cref="Bitmap"/> and GPU <see cref="Texture"/>
/// in any of the <see cref="VoiceVisualizerStyles"/>. Halftone and bars draw here; the block styles (LED, glow,
/// needles, dotted rows) draw in <see cref="VoiceVisualizerBlockPainter"/>, the curve styles (ribbons, line bundles,
/// areas, helix, contour) in <see cref="VoiceVisualizerCurvePainter"/> and the compact magenta styles in
/// <see cref="VoiceVisualizerAccentPainter"/>.
/// <para>
/// The glow pass is the visualizer's finishing shader, run per frame in Skia since UI panels can't take a custom
/// shader from a script. Its level comes from <see cref="VoiceVisualizerGlowLod"/>: at <c>Low</c> the drawn frame is
/// lifted in saturation and contrast; at <c>High</c> a copy is also saturated further and blurred wide into a faint
/// bloom laid under the sharp frame.
/// </para>
/// Reallocates its bitmaps/texture only when the canvas dimensions change (switching between inline and full).
/// </summary>
public sealed class VoiceVisualizerBitmapRenderer
{
	public const int InlineCanvasWidth = 260;
	public const int InlineCanvasHeight = 75;
	public const int FullCanvasWidth = 456;
	public const int FullCanvasHeight = 72;
	public const int WorldCanvasWidth = 184;
	public const int WorldCanvasHeight = 40;
	const float CanvasPadding = 2.5f;
	const float BarPeakCapHeight = 2.5f;

	// Finishing shader: sharp layer and bloom grade, bloom radius as a share of the canvas height
	const float SharpSaturation = 1.3f;
	const float SharpContrast = 1.06f;
	const float BloomBrightness = 1f;
	const float BloomSaturation = 1.5f;
	const float BloomRadius = 0.13f;

	Bitmap _bitmap;
	Bitmap _bloom;
	Bitmap _composite;
	Texture _texture;
	int _width;
	int _height;
	Color[] _primary = new Color[VoiceVisualizerConfig.MaxColumns];
	Color[] _secondary = new Color[VoiceVisualizerConfig.MaxColumns];
	int _cachedColumns;
	string _cachedStyle = "";
	VoiceVisualizerBlockPainter _blocks = new VoiceVisualizerBlockPainter();
	VoiceVisualizerCurvePainter _curves = new VoiceVisualizerCurvePainter();
	VoiceVisualizerAccentPainter _accents = new VoiceVisualizerAccentPainter();

	public Texture Texture => _texture;
	public int Width => _width;
	public int Height => _height;

	public VoiceVisualizerBitmapRenderer( int width, int height )
	{
		EnsureCanvas( width, height );
	}

	/// <summary>Ensures the backing bitmap and texture match <paramref name="width"/>x<paramref name="height"/>.</summary>
	public bool EnsureCanvas( int width, int height )
	{
		if ( width < 16 ) width = 16;
		if ( height < 16 ) height = 16;
		if ( _bitmap is not null && _texture is not null && _width == width && _height == height ) return false;

		Dispose();
		_width = width;
		_height = height;
		_bitmap = new Bitmap( width, height );
		_bloom = new Bitmap( width, height );
		_composite = new Bitmap( width, height );
		_bitmap.Clear( Color.Transparent );
		_composite.Clear( Color.Transparent );
		_texture = _composite.ToTexture( false );
		return true;
	}

	/// <summary>
	/// Redraws the active visualizer style and uploads it to the GPU texture. <paramref name="nameClearance"/> is the
	/// share of the width the compact styles leave free on the left (the name on a full-width card);
	/// <paramref name="pixel"/> is canvas pixels per screen pixel; <paramref name="glowLevel"/> is the finishing shader's
	/// <see cref="VoiceVisualizerGlowLod"/> level.
	/// </summary>
	public void Render(
		VoiceVisualizerWaveform waveform,
		string style,
		int columns,
		int halfRows,
		bool peakHold,
		bool micLiveSilent,
		float pulseTime,
		float nameClearance,
		float pixel,
		int glowLevel,
		string tint )
	{
		if ( _bitmap is null || _texture is null || waveform is null ) return;

		var key = VoiceVisualizerStyles.Normalize( style );
		var cols = VoiceVisualizerConfig.ClampColumns( columns );
		if ( halfRows < 3 ) halfRows = 3;
		if ( halfRows > 8 ) halfRows = 8;
		EnsureColors( key, cols );

		_bitmap.Clear( Color.Transparent );
		_bitmap.SetAntialias( true );

		if ( micLiveSilent )
		{
			RenderMicPulse( cols, pulseTime );
		}
		else if ( VoiceVisualizerStyles.IsHalftone( key ) )
		{
			RenderHalftone( waveform, cols, halfRows, peakHold );
		}
		else if ( key == VoiceVisualizerStyles.Bars )
		{
			RenderBars( waveform, cols, peakHold );
		}
		else if ( VoiceVisualizerBlockPainter.Handles( key ) )
		{
			_blocks.Paint( _bitmap, _width, _height, waveform, key, cols, _primary, _secondary, CanvasPadding );
		}
		else if ( VoiceVisualizerAccentPainter.Handles( key ) )
		{
			var left = CanvasPadding + _width * nameClearance;
			_accents.Paint( _bitmap, _width, _height, waveform, key, cols, _primary, left, CanvasPadding, pixel );
		}
		else
		{
			_curves.Paint( _bitmap, _width, _height, waveform, key, cols, _primary, _secondary, CanvasPadding );
		}

		// One colour for the whole visualizer, keeping its shapes' alpha
		if ( !micLiveSilent && tint != VoiceVisualizerConfig.TintNatural && tint != "" && tint is not null )
			_bitmap.Colorize( VoiceVisualizerStylePalette.TintColor( tint ) );

		var frame = new Rect( 0f, 0f, _width, _height );
		_composite.Clear( Color.Transparent );
		if ( glowLevel >= VoiceVisualizerGlowLod.Low ) _bitmap.Adjust( 1f, SharpContrast, SharpSaturation, 0f );
		if ( glowLevel >= VoiceVisualizerGlowLod.High )
		{
			_bloom.Clear( Color.Transparent );
			_bloom.DrawBitmap( _bitmap, frame );
			_bloom.Adjust( BloomBrightness, 1f, BloomSaturation, 0f );
			_bloom.Blur( MathF.Max( 2f, _height * BloomRadius ), true );
			_composite.DrawBitmap( _bloom, frame );
		}

		_composite.DrawBitmap( _bitmap, frame );
		_texture.Update( _composite );
	}

	/// <summary>The local player's push-to-talk is held but no sound arrives yet: a breathing row of mic dots.</summary>
	void RenderMicPulse( int cols, float pulseTime )
	{
		var pitch = (_width - CanvasPadding * 2f) / cols;
		var radius = MathF.Max( 1.2f, MathF.Min( pitch * 0.18f, _height * 0.05f ) );
		var cy = _height * 0.5f;
		for ( var c = 0; c < cols; c++ )
		{
			var wave = 0.5f + 0.5f * MathF.Sin( pulseTime * 3.6f - c * 0.28f );
			_bitmap.SetFill( VoiceVisualizerPalette.AccentLocalMic( 0.24f + 0.34f * wave ) );
			_bitmap.DrawCircle( CanvasPadding + (c + 0.5f) * pitch, cy, radius * (0.85f + 0.55f * wave) );
		}
	}

	void RenderHalftone( VoiceVisualizerWaveform waveform, int cols, int halfRows, bool peakHold )
	{
		var pitch = VoiceVisualizerDotLayout.ComputePitch( _width, _height, cols, halfRows, CanvasPadding );
		if ( pitch <= 0.5f ) return;

		var laugh = waveform.LaughterIntensity;
		var peakRadius = VoiceVisualizerDotLayout.PeakDotRadius( pitch );

		for ( var c = 0; c < cols; c++ )
		{
			var level = waveform.ColumnLevel( c );
			var peak = waveform.ColumnPeak( c );
			var cx = VoiceVisualizerDotLayout.ColumnCenterX( _width, cols, pitch, c );

			if ( level >= VoiceVisualizerDotLayout.ActiveThreshold )
			{
				var baseColor = _primary[c];
				var fill = laugh > 0.04f ? VoiceVisualizerPalette.Brighten( baseColor, laugh * 0.28f * level ) : baseColor;
				_bitmap.SetFill( fill );

				for ( var r = 0; r < halfRows; r++ )
				{
					var radius = VoiceVisualizerDotLayout.DotRadius( level, r, halfRows, pitch );
					if ( radius <= 0.15f ) break;

					var cyUpper = VoiceVisualizerDotLayout.RowCenterY( _height, pitch, r, true );
					var cyLower = VoiceVisualizerDotLayout.RowCenterY( _height, pitch, r, false );
					_bitmap.DrawCircle( cx, cyUpper, radius );
					_bitmap.DrawCircle( cx, cyLower, radius );
				}
			}

			// Peak-hold pin-dot above and below the falling envelope
			if ( peakHold && peak > level + 0.045f && peak >= VoiceVisualizerDotLayout.ActiveThreshold )
			{
				var peakRow = VoiceVisualizerDotLayout.PeakRowIndex( peak, halfRows );
				var activeRow = VoiceVisualizerDotLayout.PeakRowIndex( level, halfRows );
				if ( peakRow > activeRow && peakRow >= 0 )
				{
					_bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( _primary[c], 0.72f ) );
					var pyUpper = VoiceVisualizerDotLayout.RowCenterY( _height, pitch, peakRow, true );
					var pyLower = VoiceVisualizerDotLayout.RowCenterY( _height, pitch, peakRow, false );
					_bitmap.DrawCircle( cx, pyUpper, peakRadius );
					_bitmap.DrawCircle( cx, pyLower, peakRadius );
				}
			}
		}
	}

	void RenderBars( VoiceVisualizerWaveform waveform, int cols, bool peakHold )
	{
		var pitch = VoiceVisualizerBarLayout.ComputePitch( _width, cols, CanvasPadding );
		if ( pitch <= 0.5f ) return;

		var barW = VoiceVisualizerBarLayout.BarWidth( pitch );
		var bottomY = VoiceVisualizerBarLayout.BottomY( _height );
		var laugh = waveform.LaughterIntensity;

		for ( var c = 0; c < cols; c++ )
		{
			var leftX = VoiceVisualizerBarLayout.ColumnLeftX( _width, cols, pitch, c, barW );
			var level = waveform.ColumnLevel( c );
			var peak = waveform.ColumnPeak( c );

			if ( level >= VoiceVisualizerBarLayout.ActiveThreshold )
			{
				var barH = VoiceVisualizerBarLayout.BarHeight( level, _height, CanvasPadding );
				if ( barH > 0.5f )
				{
					var fg = laugh > 0.04f ? VoiceVisualizerPalette.Brighten( _primary[c], laugh * 0.25f * level ) : _primary[c];
					_bitmap.SetFill( fg );
					_bitmap.DrawRect( new Rect( leftX, bottomY - barH, barW, barH ) );
				}
			}

			// Floating peak-hold cap above falling bars
			if ( peakHold && peak > level + 0.045f && peak >= VoiceVisualizerBarLayout.ActiveThreshold )
			{
				var peakH = VoiceVisualizerBarLayout.BarHeight( peak, _height, CanvasPadding );
				var curH = VoiceVisualizerBarLayout.BarHeight( level, _height, CanvasPadding );
				if ( peakH > curH + BarPeakCapHeight + 1.5f )
				{
					_bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( _primary[c], 0.78f ) );
					_bitmap.DrawRect( new Rect( leftX, bottomY - peakH, barW, BarPeakCapHeight ) );
				}
			}
		}
	}

	void EnsureColors( string style, int columns )
	{
		if ( _cachedColumns == columns && _cachedStyle == style ) return;
		_cachedColumns = columns;
		_cachedStyle = style;
		VoiceVisualizerStylePalette.Fill( _primary, style, columns, false );
		VoiceVisualizerStylePalette.Fill( _secondary, style, columns, true );
	}

	public void Dispose()
	{
		if ( _bitmap is not null )
		{
			_bitmap.Dispose();
			_bitmap = null;
		}

		if ( _bloom is not null )
		{
			_bloom.Dispose();
			_bloom = null;
		}

		if ( _composite is not null )
		{
			_composite.Dispose();
			_composite = null;
		}

		if ( _texture is not null )
		{
			_texture.Dispose();
			_texture = null;
		}
	}
}
