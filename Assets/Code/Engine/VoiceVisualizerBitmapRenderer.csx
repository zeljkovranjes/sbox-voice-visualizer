/// <summary>
/// Renders a <see cref="VoiceVisualizerWaveform"/> into a reusable <see cref="Bitmap"/> and GPU <see cref="Texture"/>
/// in either visual style:
/// <list type="bullet">
/// <item><c>halftone</c> (Row 4 Col 2): symmetrical halftone dot-matrix with tapered tip dots and optional peak-hold pin-dots.</item>
/// <item><c>bars</c> (Row 1 Col 3 foreground): bottom-aligned vertical spectrum bars (cyan through yellow to crimson)
/// resting flush on the bottom of the well with optional floating peak caps.</item>
/// </list>
/// Reallocates its bitmap/texture only when the canvas dimensions change (e.g. toggling inline/stacked format).
/// </summary>
public sealed class VoiceVisualizerBitmapRenderer
{
	public const int InlineCanvasWidth = 260;
	public const int InlineCanvasHeight = 75;
	public const int StackedCanvasWidth = 440;
	public const int StackedCanvasHeight = 76;
	public const int WorldCanvasWidth = 184;
	public const int WorldCanvasHeight = 40;
	const float CanvasPadding = 2.5f;
	const float BarPeakCapHeight = 2.5f;

	Bitmap _bitmap;
	Texture _texture;
	int _width;
	int _height;
	Color[] _halftoneColors = new Color[VoiceVisualizerConfig.MaxColumns];
	Color[] _barFrontColors = new Color[VoiceVisualizerConfig.MaxColumns];
	int _cachedColumns;

	public Texture Texture => _texture;
	public int Width => _width;
	public int Height => _height;

	public VoiceVisualizerBitmapRenderer( int width, int height )
	{
		EnsureCanvas( width, height );
		EnsurePalettes( VoiceVisualizerConfig.DefaultColumns );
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
		_bitmap.Clear( Color.Transparent );
		_texture = _bitmap.ToTexture( false );
		return true;
	}

	/// <summary>Redraws the active visualizer style and uploads the bitmap to its GPU texture.</summary>
	public void Render(
		VoiceVisualizerWaveform waveform,
		string style,
		int columns,
		int halfRows,
		bool peakHold,
		bool micLiveSilent,
		float pulseTime )
	{
		if ( _bitmap is null || _texture is null || waveform is null ) return;

		var cols = VoiceVisualizerConfig.ClampColumns( columns );
		if ( halfRows < 3 ) halfRows = 3;
		if ( halfRows > 8 ) halfRows = 8;
		EnsurePalettes( cols );

		_bitmap.Clear( Color.Transparent );
		_bitmap.SetAntialias( true );

		var normalizedStyle = VoiceVisualizerConfig.NormalizeStyle( style );
		if ( normalizedStyle == VoiceVisualizerConfig.StyleBars )
		{
			RenderBars( waveform, cols, peakHold, micLiveSilent, pulseTime );
		}
		else
		{
			RenderHalftone( waveform, cols, halfRows, peakHold, micLiveSilent, pulseTime );
		}

		_texture.Update( _bitmap );
	}

	void RenderHalftone(
		VoiceVisualizerWaveform waveform,
		int cols,
		int halfRows,
		bool peakHold,
		bool micLiveSilent,
		float pulseTime )
	{
		var pitch = VoiceVisualizerDotLayout.ComputePitch( _width, _height, cols, halfRows, CanvasPadding );
		if ( pitch <= 0.5f ) return;

		var idleRadius = VoiceVisualizerDotLayout.RestingDotRadius( pitch );
		var idleUpperY = VoiceVisualizerDotLayout.RowCenterY( _height, pitch, 0, true );
		var idleLowerY = VoiceVisualizerDotLayout.RowCenterY( _height, pitch, 0, false );
		var laugh = waveform.LaughterIntensity;
		var peakRadius = VoiceVisualizerDotLayout.PeakDotRadius( pitch );

		for ( var c = 0; c < cols; c++ )
		{
			var level = waveform.ColumnLevel( c );
			var peak = waveform.ColumnPeak( c );
			var cx = VoiceVisualizerDotLayout.ColumnCenterX( _width, cols, pitch, c );

			if ( level < VoiceVisualizerDotLayout.ActiveThreshold )
			{
				if ( micLiveSilent )
				{
					var wave = 0.5f + 0.5f * MathF.Sin( pulseTime * 3.6f - c * 0.28f );
					var rPulse = idleRadius * (0.85f + 0.55f * wave);
					_bitmap.SetFill( VoiceVisualizerPalette.AccentLocalMic( 0.24f + 0.34f * wave ) );
					_bitmap.DrawCircle( cx, idleUpperY, rPulse );
					_bitmap.DrawCircle( cx, idleLowerY, rPulse );
				}
				else
				{
					_bitmap.SetFill( VoiceVisualizerPalette.IdleDotTint() );
					_bitmap.DrawCircle( cx, idleUpperY, idleRadius );
					_bitmap.DrawCircle( cx, idleLowerY, idleRadius );
				}
			}
			else
			{
				var baseColor = _halftoneColors[c];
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

			// Hardware peak-hold trailing pin-dot above and below the falling envelope
			if ( peakHold && peak > level + 0.045f && peak >= VoiceVisualizerDotLayout.ActiveThreshold )
			{
				var peakRow = VoiceVisualizerDotLayout.PeakRowIndex( peak, halfRows );
				var activeRow = VoiceVisualizerDotLayout.PeakRowIndex( level, halfRows );
				if ( peakRow > activeRow && peakRow >= 0 )
				{
					_bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( _halftoneColors[c], 0.72f ) );
					var pyUpper = VoiceVisualizerDotLayout.RowCenterY( _height, pitch, peakRow, true );
					var pyLower = VoiceVisualizerDotLayout.RowCenterY( _height, pitch, peakRow, false );
					_bitmap.DrawCircle( cx, pyUpper, peakRadius );
					_bitmap.DrawCircle( cx, pyLower, peakRadius );
				}
			}
		}
	}

	void RenderBars(
		VoiceVisualizerWaveform waveform,
		int cols,
		bool peakHold,
		bool micLiveSilent,
		float pulseTime )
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

			if ( level < VoiceVisualizerBarLayout.ActiveThreshold )
			{
				if ( micLiveSilent )
				{
					var wave = 0.5f + 0.5f * MathF.Sin( pulseTime * 3.6f - c * 0.28f );
					var h = 2.5f + 4.0f * wave;
					_bitmap.SetFill( VoiceVisualizerPalette.AccentLocalMic( 0.25f + 0.35f * wave ) );
					_bitmap.DrawRect( new Rect( leftX, bottomY - h, barW, h ) );
				}
				else
				{
					_bitmap.SetFill( VoiceVisualizerPalette.IdleDotTint() );
					_bitmap.DrawRect( new Rect( leftX, bottomY - 2.5f, barW, 2.5f ) );
				}
			}
			else
			{
				var barH = VoiceVisualizerBarLayout.BarHeight( level, _height, CanvasPadding );
				if ( barH > 0.5f )
				{
					var fg = laugh > 0.04f ? VoiceVisualizerPalette.Brighten( _barFrontColors[c], laugh * 0.25f * level ) : _barFrontColors[c];
					_bitmap.SetFill( fg );
					_bitmap.DrawRect( new Rect( leftX, bottomY - barH, barW, barH ) );
				}
			}

			// Optional floating peak-hold cap hovering above falling bars
			if ( peakHold && peak > level + 0.045f && peak >= VoiceVisualizerBarLayout.ActiveThreshold )
			{
				var peakH = VoiceVisualizerBarLayout.BarHeight( peak, _height, CanvasPadding );
				var curH = VoiceVisualizerBarLayout.BarHeight( level, _height, CanvasPadding );
				if ( peakH > curH + BarPeakCapHeight + 1.5f )
				{
					_bitmap.SetFill( VoiceVisualizerPalette.WithAlpha( _barFrontColors[c], 0.78f ) );
					_bitmap.DrawRect( new Rect( leftX, bottomY - peakH, barW, BarPeakCapHeight ) );
				}
			}
		}
	}

	void EnsurePalettes( int columns )
	{
		if ( _cachedColumns == columns ) return;
		_cachedColumns = columns;
		VoiceVisualizerPalette.FillColumnColors( _halftoneColors, columns );
		VoiceVisualizerPalette.FillBarColors( _barFrontColors, columns );
	}

	public void Dispose()
	{
		if ( _bitmap is not null )
		{
			_bitmap.Dispose();
			_bitmap = null;
		}

		if ( _texture is not null )
		{
			_texture.Dispose();
			_texture = null;
		}
	}
}
