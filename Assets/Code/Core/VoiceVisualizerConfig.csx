using System.Text.Json.Nodes;

/// <summary>
/// Configuration for the voice visualizer HUD: visual style (halftone or spectrum bars), layout format (inline or
/// full-width stacked), screen corner, dot/bar density, sensitivity, scale, hold time, and immersion toggles.
/// Shared by standalone defaults and Superuser's synced server settings.
/// </summary>
public sealed class VoiceVisualizerConfig
{
	public const int MinColumns = 16;
	public const int MaxColumns = 64;
	public const int DefaultColumns = 28;

	public const int MinRows = 6;
	public const int MaxRows = 16;
	public const int DefaultRows = 8;

	public const float MinSensitivity = 0.4f;
	public const float MaxSensitivity = 4.0f;
	public const float DefaultSensitivity = 1.4f;

	public const float MinScale = 0.7f;
	public const float MaxScale = 1.6f;
	public const float DefaultScale = 1.0f;

	public const float MinHoldSeconds = 0.1f;
	public const float MaxHoldSeconds = 2.0f;
	public const float DefaultHoldSeconds = 0.35f;

	public const string StyleHalftone = "halftone";
	public const string StyleBars = "bars";

	public const string FormatInline = "inline";
	public const string FormatStacked = "stacked";

	public const string PositionBottomRight = "bottom-right";
	public const string PositionBottomLeft = "bottom-left";
	public const string PositionTopRight = "top-right";
	public const string PositionTopLeft = "top-left";

	public bool Enabled { get; set; } = true;
	public bool ReplaceDefaultHud { get; set; } = true;
	public string Style { get; set; } = StyleHalftone;
	public string Format { get; set; } = FormatInline;
	public string Position { get; set; } = PositionBottomRight;
	public bool ShowSelf { get; set; } = true;
	public bool ShowAvatars { get; set; } = true;
	public int Columns { get; set; } = DefaultColumns;
	public int Rows { get; set; } = DefaultRows;
	public float Sensitivity { get; set; } = DefaultSensitivity;
	public float Scale { get; set; } = DefaultScale;
	public float HoldSeconds { get; set; } = DefaultHoldSeconds;

	// Immersion features
	public bool SpatialAudio { get; set; } = true;
	public bool PhoneticVisemes { get; set; } = true;
	public bool LaughterShimmer { get; set; } = true;
	public bool SmoothMotion { get; set; } = true;
	public bool PeakHold { get; set; } = true;
	public bool MicFeedback { get; set; } = true;
	public bool WorldBars { get; set; } = true;

	/// <summary>Half the total mirrored vertical dot rows (number of dots above and below the centerline).</summary>
	public int HalfRows => Math.Max( 3, ClampRows( Rows ) / 2 );

	public void Clamp()
	{
		Style = NormalizeStyle( Style );
		Format = NormalizeFormat( Format );
		Position = NormalizePosition( Position );
		Columns = ClampColumns( Columns );
		Rows = ClampRows( Rows );
		Sensitivity = ClampFloat( Sensitivity, MinSensitivity, MaxSensitivity );
		Scale = ClampFloat( Scale, MinScale, MaxScale );
		HoldSeconds = ClampFloat( HoldSeconds, MinHoldSeconds, MaxHoldSeconds );
	}

	public VoiceVisualizerConfig Clone()
	{
		var copy = new VoiceVisualizerConfig();
		copy.Enabled = Enabled;
		copy.ReplaceDefaultHud = ReplaceDefaultHud;
		copy.Style = Style;
		copy.Format = Format;
		copy.Position = Position;
		copy.ShowSelf = ShowSelf;
		copy.ShowAvatars = ShowAvatars;
		copy.Columns = Columns;
		copy.Rows = Rows;
		copy.Sensitivity = Sensitivity;
		copy.Scale = Scale;
		copy.HoldSeconds = HoldSeconds;
		copy.SpatialAudio = SpatialAudio;
		copy.PhoneticVisemes = PhoneticVisemes;
		copy.LaughterShimmer = LaughterShimmer;
		copy.SmoothMotion = SmoothMotion;
		copy.PeakHold = PeakHold;
		copy.MicFeedback = MicFeedback;
		copy.WorldBars = WorldBars;
		copy.Clamp();
		return copy;
	}

	public bool EqualsConfig( VoiceVisualizerConfig other )
	{
		if ( other is null ) return false;
		return Enabled == other.Enabled
			&& ReplaceDefaultHud == other.ReplaceDefaultHud
			&& Style == other.Style
			&& Format == other.Format
			&& Position == other.Position
			&& ShowSelf == other.ShowSelf
			&& ShowAvatars == other.ShowAvatars
			&& Columns == other.Columns
			&& Rows == other.Rows
			&& MathF.Abs( Sensitivity - other.Sensitivity ) < 0.0005f
			&& MathF.Abs( Scale - other.Scale ) < 0.0005f
			&& MathF.Abs( HoldSeconds - other.HoldSeconds ) < 0.0005f
			&& SpatialAudio == other.SpatialAudio
			&& PhoneticVisemes == other.PhoneticVisemes
			&& LaughterShimmer == other.LaughterShimmer
			&& SmoothMotion == other.SmoothMotion
			&& PeakHold == other.PeakHold
			&& MicFeedback == other.MicFeedback
			&& WorldBars == other.WorldBars;
	}

	public void ApplyPreset( string preset )
	{
		var key = (preset ?? "").Trim().ToLowerInvariant();
		if ( key == "compact" )
		{
			Columns = 22;
			Rows = 6;
			Scale = 0.9f;
		}
		else if ( key == "studio" )
		{
			Columns = 36;
			Rows = 10;
			Scale = 1.15f;
		}
		else if ( key == "standard" )
		{
			Columns = DefaultColumns;
			Rows = DefaultRows;
			Scale = DefaultScale;
		}

		Clamp();
	}

	public string ToJson()
	{
		Clamp();
		var root = new JsonObject();
		root["enabled"] = JsonValue.Create( Enabled );
		root["replaceDefaultHud"] = JsonValue.Create( ReplaceDefaultHud );
		root["style"] = JsonValue.Create( Style );
		root["format"] = JsonValue.Create( Format );
		root["position"] = JsonValue.Create( Position );
		root["showSelf"] = JsonValue.Create( ShowSelf );
		root["showAvatars"] = JsonValue.Create( ShowAvatars );
		root["columns"] = JsonValue.Create( Columns );
		root["rows"] = JsonValue.Create( Rows );
		root["sensitivity"] = JsonValue.Create( Math.Round( Sensitivity, 3 ) );
		root["scale"] = JsonValue.Create( Math.Round( Scale, 3 ) );
		root["holdSeconds"] = JsonValue.Create( Math.Round( HoldSeconds, 3 ) );
		root["spatialAudio"] = JsonValue.Create( SpatialAudio );
		root["phoneticVisemes"] = JsonValue.Create( PhoneticVisemes );
		root["laughterShimmer"] = JsonValue.Create( LaughterShimmer );
		root["smoothMotion"] = JsonValue.Create( SmoothMotion );
		root["peakHold"] = JsonValue.Create( PeakHold );
		root["micFeedback"] = JsonValue.Create( MicFeedback );
		root["worldBars"] = JsonValue.Create( WorldBars );
		return root.ToJsonString();
	}

	public static VoiceVisualizerConfig FromJson( string json )
	{
		var config = new VoiceVisualizerConfig();
		if ( string.IsNullOrWhiteSpace( json ) ) return config;

		JsonNode parsed = null;
		try
		{
			parsed = JsonNode.Parse( json );
		}
		catch ( Exception )
		{
			return config;
		}

		var obj = parsed as JsonObject;
		if ( obj is null ) return config;

		config.Enabled = ReadBool( obj, "enabled", config.Enabled );
		config.ReplaceDefaultHud = ReadBool( obj, "replaceDefaultHud", config.ReplaceDefaultHud );
		config.Style = ReadString( obj, "style", config.Style );
		config.Format = ReadString( obj, "format", config.Format );
		config.Position = ReadString( obj, "position", config.Position );
		config.ShowSelf = ReadBool( obj, "showSelf", config.ShowSelf );
		config.ShowAvatars = ReadBool( obj, "showAvatars", config.ShowAvatars );
		config.Columns = ReadInt( obj, "columns", config.Columns );
		config.Rows = ReadInt( obj, "rows", config.Rows );
		config.Sensitivity = ReadFloat( obj, "sensitivity", config.Sensitivity );
		config.Scale = ReadFloat( obj, "scale", config.Scale );
		config.HoldSeconds = ReadFloat( obj, "holdSeconds", config.HoldSeconds );
		config.SpatialAudio = ReadBool( obj, "spatialAudio", config.SpatialAudio );
		config.PhoneticVisemes = ReadBool( obj, "phoneticVisemes", config.PhoneticVisemes );
		config.LaughterShimmer = ReadBool( obj, "laughterShimmer", config.LaughterShimmer );
		config.SmoothMotion = ReadBool( obj, "smoothMotion", config.SmoothMotion );
		config.PeakHold = ReadBool( obj, "peakHold", config.PeakHold );
		config.MicFeedback = ReadBool( obj, "micFeedback", config.MicFeedback );
		config.WorldBars = ReadBool( obj, "worldBars", config.WorldBars );
		config.Clamp();
		return config;
	}

	public static string NormalizeStyle( string value )
	{
		var key = (value ?? "").Trim().ToLowerInvariant();
		if ( key == StyleBars ) return StyleBars;
		return StyleHalftone;
	}

	public static string NormalizeFormat( string value )
	{
		var key = (value ?? "").Trim().ToLowerInvariant();
		if ( key == FormatStacked ) return FormatStacked;
		return FormatInline;
	}

	public static string NormalizePosition( string value )
	{
		var key = (value ?? "").Trim().ToLowerInvariant();
		if ( key == PositionBottomLeft ) return PositionBottomLeft;
		if ( key == PositionTopRight ) return PositionTopRight;
		if ( key == PositionTopLeft ) return PositionTopLeft;
		return PositionBottomRight;
	}

	public static int ClampColumns( int value )
	{
		if ( value < MinColumns ) return MinColumns;
		if ( value > MaxColumns ) return MaxColumns;
		return value;
	}

	public static int ClampRows( int value )
	{
		if ( value < MinRows ) value = MinRows;
		if ( value > MaxRows ) value = MaxRows;
		// Even row count guarantees exact vertical symmetry around the horizontal centerline
		if ( (value % 2) != 0 ) value++;
		if ( value > MaxRows ) value = MaxRows;
		return value;
	}

	static float ClampFloat( float value, float min, float max )
	{
		if ( float.IsNaN( value ) || float.IsInfinity( value ) ) return min;
		if ( value < min ) return min;
		if ( value > max ) return max;
		return value;
	}

	static bool ReadBool( JsonObject obj, string key, bool fallback )
	{
		var node = obj[key];
		if ( node is null ) return fallback;
		try
		{
			return node.GetValue<bool>();
		}
		catch ( Exception )
		{
			return fallback;
		}
	}

	static string ReadString( JsonObject obj, string key, string fallback )
	{
		var node = obj[key];
		if ( node is null ) return fallback;
		try
		{
			return node.GetValue<string>() ?? fallback;
		}
		catch ( Exception )
		{
			return fallback;
		}
	}

	static int ReadInt( JsonObject obj, string key, int fallback )
	{
		var node = obj[key];
		if ( node is null ) return fallback;
		try
		{
			return node.GetValue<int>();
		}
		catch ( Exception )
		{
			return fallback;
		}
	}

	static float ReadFloat( JsonObject obj, string key, float fallback )
	{
		var node = obj[key];
		if ( node is null ) return fallback;
		try
		{
			return (float)node.GetValue<double>();
		}
		catch ( Exception )
		{
			return fallback;
		}
	}
}
