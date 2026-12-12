/// <summary>Engine-free tests for <see cref="VoiceVisualizerConfig"/> clamping, styles, formats, presets, and JSON round-tripping.</summary>
public static class VoiceVisualizerConfigTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();

		// Defaults
		var def = new VoiceVisualizerConfig();
		if ( !def.Enabled ) fail.Add( "default Enabled should be true" );
		if ( def.Style != VoiceVisualizerStyles.Halftone ) fail.Add( "default Style should be halftone" );
		if ( def.Format != VoiceVisualizerConfig.FormatInline ) fail.Add( "default Format should be inline" );
		if ( def.Position != VoiceVisualizerConfig.PositionBottomRight ) fail.Add( "default Position should be bottom-right" );
		if ( def.Columns != 28 || def.Rows != 8 || def.HalfRows != 4 ) fail.Add( "default matrix should be 28x8 (half 4)" );
		if ( !def.SpatialAudio || !def.PhoneticVisemes || !def.LaughterShimmer || !def.SmoothMotion || !def.PeakHold || !def.MicFeedback || !def.WorldBars )
			fail.Add( "all immersion toggles should default to true" );
		if ( def.Glow != VoiceVisualizerConfig.GlowAuto ) fail.Add( "glow should default to auto" );
		if ( VoiceVisualizerConfig.NormalizeGlow( " LOW " ) != VoiceVisualizerConfig.GlowLow || VoiceVisualizerConfig.NormalizeGlow( "ultra" ) != VoiceVisualizerConfig.GlowAuto )
			fail.Add( "glow quality should normalise known levels and fall back to auto" );

		// Clamping & normalization
		var clamped = new VoiceVisualizerConfig();
		clamped.Columns = 999;
		clamped.Rows = 11;
		clamped.Sensitivity = -5f;
		clamped.Scale = 9f;
		clamped.HoldSeconds = 99f;
		clamped.Style = "unknown-style";
		clamped.Format = "unknown-format";
		clamped.Position = "invalid-corner";
		clamped.Clamp();
		if ( clamped.Columns != VoiceVisualizerConfig.MaxColumns ) fail.Add( "Columns should clamp to MaxColumns" );
		if ( clamped.Rows != 12 ) fail.Add( "odd Rows=11 should round up to even 12" );
		if ( MathF.Abs( clamped.Sensitivity - VoiceVisualizerConfig.MinSensitivity ) > 0.001f ) fail.Add( "Sensitivity should clamp to MinSensitivity" );
		if ( MathF.Abs( clamped.Scale - VoiceVisualizerConfig.MaxScale ) > 0.001f ) fail.Add( "Scale should clamp to MaxScale" );
		if ( MathF.Abs( clamped.HoldSeconds - VoiceVisualizerConfig.MaxHoldSeconds ) > 0.001f ) fail.Add( "HoldSeconds should clamp to MaxHoldSeconds" );
		if ( clamped.Style != VoiceVisualizerStyles.Halftone ) fail.Add( "invalid style should fall back to halftone" );
		if ( clamped.Format != VoiceVisualizerConfig.FormatInline ) fail.Add( "invalid format should fall back to inline" );
		if ( clamped.Position != VoiceVisualizerConfig.PositionBottomRight ) fail.Add( "invalid position should fall back to bottom-right" );

		// JSON round-trip across all fields
		var custom = new VoiceVisualizerConfig();
		custom.Enabled = false;
		custom.Style = VoiceVisualizerStyles.Contour;
		custom.Format = VoiceVisualizerConfig.FormatFull;
		custom.Position = VoiceVisualizerConfig.PositionTopLeft;
		custom.ShowSelf = false;
		custom.ShowAvatars = false;
		custom.Columns = 40;
		custom.Rows = 14;
		custom.Sensitivity = 2.25f;
		custom.Scale = 1.25f;
		custom.HoldSeconds = 0.75f;
		custom.SpatialAudio = false;
		custom.PhoneticVisemes = false;
		custom.LaughterShimmer = false;
		custom.SmoothMotion = false;
		custom.PeakHold = false;
		custom.MicFeedback = false;
		custom.WorldBars = false;
		custom.Glow = VoiceVisualizerConfig.GlowOff;
		var parsed = VoiceVisualizerConfig.FromJson( custom.ToJson() );
		if ( !custom.EqualsConfig( parsed ) ) fail.Add( "JSON round-trip changed config values" );

		// Malformed JSON falls back cleanly
		var broken = VoiceVisualizerConfig.FromJson( "{not valid json" );
		if ( !broken.EqualsConfig( new VoiceVisualizerConfig() ) ) fail.Add( "malformed JSON should return defaults" );

		// Every style survives normalisation; case and whitespace are ignored
		var listed = VoiceVisualizerStyles.ChoiceList.Split( ',' );
		if ( listed.Length != VoiceVisualizerStyles.Count ) fail.Add( "ChoiceList should name every style once" );
		for ( var i = 0; i < VoiceVisualizerStyles.Count; i++ )
		{
			var key = VoiceVisualizerStyles.At( i );
			if ( i < listed.Length && listed[i] != key ) fail.Add( $"ChoiceList position {i} should be {key}" );
			if ( VoiceVisualizerStyles.Normalize( "  " + key.ToUpperInvariant() + " " ) != key ) fail.Add( $"style {key} should normalise to itself" );
		}

		if ( VoiceVisualizerStyles.IsKnown( "stacked" ) || VoiceVisualizerConfig.IsKnownFormat( "stacked" ) ) fail.Add( "stacked is no longer a style or format" );
		if ( !VoiceVisualizerStyles.IsSpectrum( VoiceVisualizerStyles.Contour ) || VoiceVisualizerStyles.IsSpectrum( VoiceVisualizerStyles.Ribbon ) )
			fail.Add( "contour reads the viseme spectrum, ribbon the loudness history" );
		if ( VoiceVisualizerStyles.ColumnsFor( VoiceVisualizerStyles.Ribbon, 28, true ) <= VoiceVisualizerStyles.ColumnsFor( VoiceVisualizerStyles.Ribbon, 28, false ) )
			fail.Add( "full format should widen the data columns" );

		// Presets
		var preset = new VoiceVisualizerConfig();
		preset.ApplyPreset( "studio" );
		if ( preset.Columns != 36 || preset.Rows != 10 ) fail.Add( "studio preset should set 36x10" );
		preset.ApplyPreset( "compact" );
		if ( preset.Columns != 22 || preset.Rows != 6 ) fail.Add( "compact preset should set 22x6" );

		return fail;
	}
}
