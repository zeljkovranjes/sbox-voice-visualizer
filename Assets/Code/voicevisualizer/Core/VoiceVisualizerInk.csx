/// <summary>
/// The colours one canvas draws with, mixed once when its style, colour or column count changes: every column's main
/// and second colour, the line colour, and the stops for fills that run across a whole shape. Engine-free.
/// </summary>
public sealed class VoiceVisualizerInk
{
	string _style = "";
	string _tint = "";
	int _columns;

	/// <summary>Main colour of each column.</summary>
	public Color[] Main { get; private set; } = new Color[VoiceVisualizerWaveform.MaxColumns];

	/// <summary>Second colour of each column.</summary>
	public Color[] Second { get; private set; } = new Color[VoiceVisualizerWaveform.MaxColumns];
	public Color[] MainStops { get; private set; } = new Color[0];
	public Color[] SecondStops { get; private set; } = new Color[0];
	public Color Line { get; private set; }

	/// <summary>Goes up when the colours change, for what a painter makes from them.</summary>
	public int Version { get; private set; }

	/// <summary><paramref name="tint"/> is <c>natural</c>, a named colour or a #hex.</summary>
	public void Mix( string style, string tint, int columns )
	{
		if ( columns == _columns && style == _style && tint == _tint ) return;
		if ( style != _style || tint != _tint )
		{
			MainStops = Stops( VoiceVisualizerPalette.Main( style ), tint );
			SecondStops = Stops( VoiceVisualizerPalette.Second( style ), tint );
			Line = Stops( VoiceVisualizerPalette.Line( style ), tint )[0];
			Version++;
		}

		_style = style;
		_tint = tint;
		_columns = columns;
		for ( var i = 0; i < columns; i++ )
		{
			var u = columns > 1 ? i / (float)(columns - 1) : 0.5f;
			Main[i] = VoiceVisualizerPalette.Ramp( MainStops, u );
			Second[i] = VoiceVisualizerPalette.Ramp( SecondStops, u );
		}
	}

	static Color[] Stops( string list, string tint )
	{
		var stops = VoiceVisualizerPalette.Stops( list );
		var hex = VoiceVisualizerPalette.IsHex( tint ) ? tint : VoiceVisualizerPalette.NamedTint( tint );
		var dye = VoiceVisualizerPalette.FromHex( hex );
		for ( var i = 0; i < stops.Length; i++ )
		{
			if ( hex != "" ) stops[i] = VoiceVisualizerPalette.Dye( stops[i], dye );
			stops[i] = VoiceVisualizerPalette.Vivid( stops[i] );
		}

		return stops;
	}
}
