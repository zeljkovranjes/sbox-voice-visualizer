/// <summary>Engine-free tests for <see cref="VoiceVisualizerConfig"/> clamping, presets, and JSON round-tripping.</summary>
public static class VoiceVisualizerConfigTests
{
	public static List<string> Run()
	{
		var fail = new List<string>();

		// Defaults
		var def = new VoiceVisualizerConfig();
		if ( !def.Enabled ) fail.Add( "default Enabled should be true" );
		if ( !def.ReplaceDefaultHud ) fail.Add( "default ReplaceDefaultHud should be true" );
		if ( def.Position != VoiceVisualizerConfig.PositionBottomRight ) fail.Add( "default Position should be bottom-right" );
		if ( def.Columns != 32 || def.Rows != 12 || def.HalfRows != 6 ) fail.Add( "default matrix should be 32x12 (half 6)" );

		// Clamping & even-row enforcement
		var clamped = new VoiceVisualizerConfig();
		clamped.Columns = 999;
		clamped.Rows = 11;
		clamped.Sensitivity = -5f;
		clamped.Scale = 9f;
		clamped.HoldSeconds = 99f;
		clamped.Position = "invalid-corner";
		clamped.Clamp();
		if ( clamped.Columns != VoiceVisualizerConfig.MaxColumns ) fail.Add( "Columns should clamp to MaxColumns" );
		if ( clamped.Rows != 12 ) fail.Add( "odd Rows=11 should round up to even 12" );
		if ( MathF.Abs( clamped.Sensitivity - VoiceVisualizerConfig.MinSensitivity ) > 0.001f ) fail.Add( "Sensitivity should clamp to MinSensitivity" );
		if ( MathF.Abs( clamped.Scale - VoiceVisualizerConfig.MaxScale ) > 0.001f ) fail.Add( "Scale should clamp to MaxScale" );
		if ( MathF.Abs( clamped.HoldSeconds - VoiceVisualizerConfig.MaxHoldSeconds ) > 0.001f ) fail.Add( "HoldSeconds should clamp to MaxHoldSeconds" );
		if ( clamped.Position != VoiceVisualizerConfig.PositionBottomRight ) fail.Add( "invalid position should fall back to bottom-right" );

		// JSON round-trip
		var custom = new VoiceVisualizerConfig();
		custom.Enabled = false;
		custom.ReplaceDefaultHud = false;
		custom.Position = VoiceVisualizerConfig.PositionTopLeft;
		custom.ShowSelf = false;
		custom.ShowAvatars = false;
		custom.Columns = 40;
		custom.Rows = 16;
		custom.Sensitivity = 2.25f;
		custom.Scale = 1.25f;
		custom.HoldSeconds = 0.75f;
		var parsed = VoiceVisualizerConfig.FromJson( custom.ToJson() );
		if ( !custom.EqualsConfig( parsed ) ) fail.Add( "JSON round-trip changed config values" );

		// Malformed JSON falls back cleanly
		var broken = VoiceVisualizerConfig.FromJson( "{not valid json" );
		if ( !broken.EqualsConfig( new VoiceVisualizerConfig() ) ) fail.Add( "malformed JSON should return defaults" );

		// Presets
		var preset = new VoiceVisualizerConfig();
		preset.ApplyPreset( "studio" );
		if ( preset.Columns != 44 || preset.Rows != 16 ) fail.Add( "studio preset should set 44x16" );
		preset.ApplyPreset( "compact" );
		if ( preset.Columns != 24 || preset.Rows != 8 ) fail.Add( "compact preset should set 24x8" );

		return fail;
	}
}
