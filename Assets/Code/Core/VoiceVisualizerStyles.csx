/// <summary>
/// The visualizer styles and which live voice data each one draws. Waveform styles draw the scrolling loudness
/// history (newest sound on the left, except <see cref="Scroll"/>, which scrolls toward the name); spectrum styles
/// draw the 14 lipsync viseme bands (vowels left, sibilants right). A silent speaker draws nothing.
/// <see cref="Phase"/> is the one style whose shape is a drawn sine wave: the voice sets its height and how far it
/// has moved, not its form.
/// </summary>
public static class VoiceVisualizerStyles
{
	public const string Halftone = "halftone";
	public const string Ember = "ember";
	public const string Bars = "bars";
	public const string Led = "led";
	public const string Glow = "glow";
	public const string Needles = "needles";
	public const string Ribbon = "ribbon";
	public const string Bloom = "bloom";
	public const string Strings = "strings";
	public const string Lens = "lens";
	public const string Hills = "hills";
	public const string Dots = "dots";
	public const string Tide = "tide";
	public const string Peaks = "peaks";
	public const string Skyline = "skyline";
	public const string Helix = "helix";
	public const string Contour = "contour";
	public const string Scroll = "scroll";
	public const string Scope = "scope";
	public const string Phase = "phase";
	public const string Vu = "vu";

	public const int Count = 21;

	/// <summary>Comma-separated style keys in menu order (Superuser's choice list).</summary>
	public const string ChoiceList = "halftone,ember,bars,led,glow,needles,ribbon,bloom,strings,lens,hills,dots,tide,peaks,skyline,helix,contour,scroll,scope,phase,vu";

	/// <summary>The style key at menu position <paramref name="index"/>; out of range gives <see cref="Halftone"/>.</summary>
	public static string At( int index )
	{
		if ( index == 1 ) return Ember;
		if ( index == 2 ) return Bars;
		if ( index == 3 ) return Led;
		if ( index == 4 ) return Glow;
		if ( index == 5 ) return Needles;
		if ( index == 6 ) return Ribbon;
		if ( index == 7 ) return Bloom;
		if ( index == 8 ) return Strings;
		if ( index == 9 ) return Lens;
		if ( index == 10 ) return Hills;
		if ( index == 11 ) return Dots;
		if ( index == 12 ) return Tide;
		if ( index == 13 ) return Peaks;
		if ( index == 14 ) return Skyline;
		if ( index == 15 ) return Helix;
		if ( index == 16 ) return Contour;
		if ( index == 17 ) return Scroll;
		if ( index == 18 ) return Scope;
		if ( index == 19 ) return Phase;
		if ( index == 20 ) return Vu;
		return Halftone;
	}

	/// <summary>One-line description of a style for command help.</summary>
	public static string Describe( string style )
	{
		var key = Normalize( style );
		if ( key == Ember ) return "orange halftone dots";
		if ( key == Bars ) return "spectrum bars";
		if ( key == Led ) return "segmented LED meter";
		if ( key == Glow ) return "glowing mirrored bars";
		if ( key == Needles ) return "pink needle spikes";
		if ( key == Ribbon ) return "magenta and violet ribbon";
		if ( key == Bloom ) return "three-layer pink ribbon";
		if ( key == Strings ) return "rainbow line bundles";
		if ( key == Lens ) return "mirrored rainbow lenses";
		if ( key == Hills ) return "violet hill outlines";
		if ( key == Dots ) return "rows of dotted waves";
		if ( key == Tide ) return "teal and pink tide areas";
		if ( key == Peaks ) return "teal mountain areas";
		if ( key == Skyline ) return "teal and pink skyline";
		if ( key == Helix ) return "cyan and pink helix strands";
		if ( key == Contour ) return "contour rings";
		if ( key == Scroll ) return "thin bars scrolling toward the name";
		if ( key == Scope ) return "single glowing oscilloscope line";
		if ( key == Phase ) return "two magenta sine waves";
		if ( key == Vu ) return "segmented VU meter";
		return "rainbow halftone dots";
	}

	/// <summary>Lower-cases <paramref name="value"/> and returns it when it names a style, else <see cref="Halftone"/>.</summary>
	public static string Normalize( string value )
	{
		var key = (value ?? "").Trim().ToLowerInvariant();
		for ( var i = 0; i < Count; i++ )
		{
			var style = At( i );
			if ( style == key ) return style;
		}

		return Halftone;
	}

	/// <summary>True when <paramref name="value"/> names a style exactly (after trimming and lower-casing).</summary>
	public static bool IsKnown( string value )
	{
		var key = (value ?? "").Trim().ToLowerInvariant();
		for ( var i = 0; i < Count; i++ )
		{
			if ( At( i ) == key ) return true;
		}

		return false;
	}

	/// <summary>True for styles that draw the lipsync viseme spectrum instead of the loudness history.</summary>
	public static bool IsSpectrum( string style )
	{
		return style == Bars || style == Strings || style == Lens || style == Hills
			|| style == Peaks || style == Skyline || style == Contour;
	}

	/// <summary>True for the dot-matrix styles, whose column count follows the canvas dot pitch.</summary>
	public static bool IsHalftone( string style ) => style == Halftone || style == Ember;

	/// <summary>
	/// True for the compact styles that stay to the right of the name on a full-width card (the scrolling bars, the
	/// oscilloscope, the phase ribbon and the VU meter).
	/// </summary>
	public static bool KeepsClearOfName( string style ) => style == Scroll || style == Scope || style == Phase || style == Vu;

	/// <summary>Data columns for a non-halftone style: the configured count, widened for the full-width format.</summary>
	public static int ColumnsFor( string style, int columns, bool fullWidth )
	{
		var cols = VoiceVisualizerConfig.ClampColumns( columns );
		if ( fullWidth ) cols = VoiceVisualizerConfig.ClampColumns( (int)MathF.Round( cols * 1.75f ) );
		if ( style == Needles ) cols = VoiceVisualizerConfig.ClampColumns( (int)MathF.Round( cols * 1.3f ) );
		return cols;
	}
}
