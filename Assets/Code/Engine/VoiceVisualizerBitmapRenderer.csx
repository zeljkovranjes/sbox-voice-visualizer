/// <summary>
/// Renders a <see cref="VoiceVisualizerWaveform"/> into a reusable <see cref="Bitmap"/> and GPU <see cref="Texture"/>
/// as a symmetrical vertical halftone dot-matrix waveform using the vibrant left-to-right gradient from
/// <see cref="VoiceVisualizerPalette"/>.
/// </summary>
public sealed class VoiceVisualizerBitmapRenderer
{
	public const int CanvasWidth = 260;
	public const int CanvasHeight = 75;
	const float CanvasPadding = 2.5f;

	Bitmap _bitmap;
	Texture _texture;
	Color[] _columnColors = new Color[VoiceVisualizerConfig.MaxColumns];
	int _cachedColumns;

	public Texture Texture => _texture;

	public VoiceVisualizerBitmapRenderer()
	{
		_bitmap = new Bitmap( CanvasWidth, CanvasHeight );
		_bitmap.Clear( Color.Transparent );
		_texture = _bitmap.ToTexture( false );
		EnsurePalette( VoiceVisualizerConfig.DefaultColumns );
	}

	/// <summary>Redraws the halftone dot-matrix waveform and uploads the updated bitmap to the texture.</summary>
	public void Render( VoiceVisualizerWaveform waveform, int columns, int halfRows )
	{
		if ( _bitmap is null || _texture is null || waveform is null ) return;

		var cols = VoiceVisualizerConfig.ClampColumns( columns );
		if ( halfRows < 3 ) halfRows = 3;
		if ( halfRows > 9 ) halfRows = 9;
		EnsurePalette( cols );

		_bitmap.Clear( Color.Transparent );
		_bitmap.SetAntialias( true );

		var pitch = VoiceVisualizerDotLayout.ComputePitch( CanvasWidth, CanvasHeight, cols, halfRows, CanvasPadding );
		if ( pitch <= 0.5f )
		{
			_texture.Update( _bitmap );
			return;
		}

		var idleRadius = VoiceVisualizerDotLayout.RestingDotRadius( pitch );
		var idleColor = VoiceVisualizerPalette.IdleDotTint();
		var idleUpperY = VoiceVisualizerDotLayout.RowCenterY( CanvasHeight, pitch, 0, true );
		var idleLowerY = VoiceVisualizerDotLayout.RowCenterY( CanvasHeight, pitch, 0, false );

		for ( var c = 0; c < cols; c++ )
		{
			var level = waveform.ColumnLevel( c );
			var cx = VoiceVisualizerDotLayout.ColumnCenterX( CanvasWidth, cols, pitch, c );

			if ( level < VoiceVisualizerDotLayout.ActiveThreshold )
			{
				_bitmap.SetFill( idleColor );
				_bitmap.DrawCircle( cx, idleUpperY, idleRadius );
				_bitmap.DrawCircle( cx, idleLowerY, idleRadius );
				continue;
			}

			_bitmap.SetFill( _columnColors[c] );
			for ( var r = 0; r < halfRows; r++ )
			{
				var radius = VoiceVisualizerDotLayout.DotRadius( level, r, halfRows, pitch );
				if ( radius <= 0.15f ) break;

				var cyUpper = VoiceVisualizerDotLayout.RowCenterY( CanvasHeight, pitch, r, true );
				var cyLower = VoiceVisualizerDotLayout.RowCenterY( CanvasHeight, pitch, r, false );
				_bitmap.DrawCircle( cx, cyUpper, radius );
				_bitmap.DrawCircle( cx, cyLower, radius );
			}
		}

		_texture.Update( _bitmap );
	}

	void EnsurePalette( int columns )
	{
		if ( _cachedColumns == columns ) return;
		_cachedColumns = columns;
		VoiceVisualizerPalette.FillColumnColors( _columnColors, columns );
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
