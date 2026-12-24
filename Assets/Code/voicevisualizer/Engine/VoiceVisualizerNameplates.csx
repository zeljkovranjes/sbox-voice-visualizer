/// <summary>
/// Hides the speaking glow Sandbox draws around a talking player's nameplate avatar while the visualizer is on (its
/// overhead bars take that place), and shows it again when the visualizer is turned off, including when its Superuser
/// module is disabled. Each nameplate gets one stylesheet rule keyed to a class; switching is adding or removing that
/// class. Checked twice a second, so nameplates that spawn later are covered too.
/// </summary>
public sealed class VoiceVisualizerNameplates
{
	const string QuietClass = "vv-quiet";
	const string ReadyClass = "vv-nameplate";
	const string QuietRule = ".vv-quiet .speaking-glow { display: none; }";
	const float CheckSeconds = 0.5f;

	float _checkedAt = -100f;
	bool _hiding;

	public void Sync( Scene scene, bool hide )
	{
		if ( scene is null ) return;
		if ( hide == _hiding && RealTime.Now - _checkedAt < CheckSeconds ) return;
		_checkedAt = RealTime.Now;
		_hiding = hide;

		foreach ( var nameplate in scene.GetAllComponents<Nameplate>() )
		{
			if ( nameplate is null || !nameplate.IsValid() ) continue;
			var panel = nameplate.Panel;
			if ( panel is null ) continue;

			if ( !panel.HasClass( ReadyClass ) )
			{
				if ( !hide ) continue;
				panel.StyleSheet.Parse( QuietRule, true );
				panel.AddClass( ReadyClass );
			}

			panel.SetClass( QuietClass, hide );
		}
	}
}
