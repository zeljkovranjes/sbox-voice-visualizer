/// <summary>
/// What the painters draw one picture with: the canvas, its layout, the voice and the colours. One per canvas, reused.
/// </summary>
public sealed class VoiceVisualizerFrame
{
	public Bitmap Bitmap { get; set; }
	public int Width { get; set; }
	public int Height { get; set; }

	/// <summary>Canvas pixels per interface pixel.</summary>
	public float Pixel { get; set; } = 1f;

	/// <summary>Where the picture starts: right of the name for the compact styles on a full card.</summary>
	public int Left { get; set; }

	/// <summary>The avatar and name lie over the left of the picture.</summary>
	public bool BesideName { get; set; }
	public int Pitch { get; set; }
	public int Columns { get; set; }

	/// <summary>Draw the recent peaks beyond the live voice.</summary>
	public bool Peaks { get; set; } = true;
	public VoiceVisualizerWaveform Voice { get; set; }
	public VoiceVisualizerInk Ink { get; private set; } = new VoiceVisualizerInk();

	int _version = -1;
	Gradient _main;
	Gradient _second;

	/// <summary>Whole canvas pixels for <paramref name="size"/> interface pixels, at least 1.</summary>
	public int Px( float size ) => Math.Max( 1, (int)MathF.Round( size * Pixel ) );

	/// <summary>The column's colour, lighter while the speaker laughs.</summary>
	public void FillColumn( Color color, float level )
	{
		var laugh = Voice.Laughter;
		Bitmap.SetFill( laugh > 0f ? VoiceVisualizerPalette.Brighten( color, laugh * 0.5f * level ) : color );
	}

	/// <summary>Fills what comes next with the main (or second) colours running left to right.</summary>
	public void FillAcross( bool second )
	{
		MixGradients();
		Bitmap.SetLinearGradient( new Vector2( Left, 0f ), new Vector2( Width, 0f ), second ? _second : _main );
	}

	/// <summary>The main colours running down from <paramref name="top"/> to <paramref name="bottom"/>.</summary>
	public void FillDown( float top, float bottom )
	{
		MixGradients();
		Bitmap.SetLinearGradient( new Vector2( 0f, top ), new Vector2( 0f, bottom ), _main );
	}

	void MixGradients()
	{
		if ( _version == Ink.Version ) return;
		_version = Ink.Version;
		_main = Across( Ink.MainStops );
		_second = Across( Ink.SecondStops );
	}

	static Gradient Across( Color[] stops )
	{
		var frames = new Gradient.ColorFrame[stops.Length];
		for ( var i = 0; i < stops.Length; i++ ) frames[i] = new Gradient.ColorFrame( stops.Length > 1 ? i / (float)(stops.Length - 1) : 0f, stops[i] );
		return new Gradient( frames );
	}
}
