/// <summary>Engine-free tests for <see cref="VoiceVisualizerConfig"/> clamping, styles, formats, presets, and JSON round-tripping.</summary>
public static class VoiceVisualizerConfigTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();

		// Defaults
		var def = new VoiceVisualizerConfig();
		if ( !def.Enabled ) fail.Add( "default Enabled should be true" );
		if ( !def.ReplaceDefaultHud ) fail.Add( "default ReplaceDefaultHud should be true" );
		if ( def.Style != VoiceVisualizerConfig.StyleHalftone ) fail.Add( "default Style should be halftone" );
		if ( def.Format != VoiceVisualizerConfig.FormatInline ) fail.Add( "default Format should be inline" );
		if ( def.Position != VoiceVisualizerConfig.PositionBottomRight ) fail.Add( "default Position should be bottom-right" );
		if ( def.Columns != 28 || def.Rows != 8 || def.HalfRows != 4 ) fail.Add( "default matrix should be 28x8 (half 4)" );
		if ( !def.SpatialAudio || !def.PhoneticVisemes || !def.LaughterShimmer || !def.SmoothMotion || !def.PeakHold || !def.MicFeedback || !def.WorldBars )
			fail.Add( "all immersion toggles should default to true" );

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
		if ( clamped.Style != VoiceVisualizerConfig.StyleHalftone ) fail.Add( "invalid style should fall back to halftone" );
		if ( clamped.Format != VoiceVisualizerConfig.FormatInline ) fail.Add( "invalid format should fall back to inline" );
		if ( clamped.Position != VoiceVisualizerConfig.PositionBottomRight ) fail.Add( "invalid position should fall back to bottom-right" );

		// JSON round-trip across all fields
		var custom = new VoiceVisualizerConfig();
		custom.Enabled = false;
		custom.ReplaceDefaultHud = false;
		custom.Style = VoiceVisualizerConfig.StyleBars;
		custom.Format = VoiceVisualizerConfig.FormatStacked;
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
		var parsed = VoiceVisualizerConfig.FromJson( custom.ToJson() );
		if ( !custom.EqualsConfig( parsed ) ) fail.Add( "JSON round-trip changed config values" );

		// Malformed JSON falls back cleanly
		var broken = VoiceVisualizerConfig.FromJson( "{not valid json" );
		if ( !broken.EqualsConfig( new VoiceVisualizerConfig() ) ) fail.Add( "malformed JSON should return defaults" );

		// Presets
		var preset = new VoiceVisualizerConfig();
		preset.ApplyPreset( "studio" );
		if ( preset.Columns != 36 || preset.Rows != 10 ) fail.Add( "studio preset should set 36x10" );
		preset.ApplyPreset( "compact" );
		if ( preset.Columns != 22 || preset.Rows != 6 ) fail.Add( "compact preset should set 22x6" );

		return fail;
	}
}
