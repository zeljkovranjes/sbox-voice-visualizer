/// <summary>
/// Host only, while the Superuser module runs: every couple of seconds works out each connected player's own look
/// from their Superuser rank (a rank's own value of the style or colour setting, see <c>/set ... --rank</c>) and
/// whether they hold <c>voicevisualizer.use</c>, and publishes the ones that differ from the server's through
/// <see cref="VoiceVisualizerNet.ApplyLooks"/>. Polled because rank and membership changes raise no module hook.
/// </summary>
public sealed class VoiceVisualizerLooks : Component
{
	const float IntervalSeconds = 2f;

	float _next;

	protected override void OnUpdate()
	{
		if ( RealTime.Now < _next ) return;
		_next = RealTime.Now + IntervalSeconds;
		Publish();
	}

	/// <summary>Works the looks out now (after a setting changed, a player joined or left).</summary>
	public void Publish()
	{
		var net = VoiceVisualizerNet.Find( Scene );
		if ( net is null ) return;

		var serverStyle = VoiceVisualizerStyles.Normalize( Superuser.SettingValue( VoiceVisualizerSuperuserModule.KeyStyle ) );
		var serverTint = VoiceVisualizerConfig.NormalizeTint( Superuser.SettingValue( VoiceVisualizerSuperuserModule.KeyTint ) );
		var serverFormat = VoiceVisualizerConfig.NormalizeFormat( Superuser.SettingValue( VoiceVisualizerSuperuserModule.KeyFormat ) );
		var looks = "";
		foreach ( var player in Connection.All )
		{
			if ( player is null ) continue;
			var look = LookOf( player, serverStyle, serverTint, serverFormat );
			if ( look == "" ) continue;
			if ( looks != "" ) looks += ";";
			looks += player.SteamId.ToString() + "=" + look;
		}

		net.ApplyLooks( looks );
	}

	// "off" without the permission, "style:tint:format" when any differs from the server's, else ""
	static string LookOf( Connection player, string serverStyle, string serverTint, string serverFormat )
	{
		if ( !Superuser.Has( player, VoiceVisualizerSuperuserModule.PermUse ) ) return VoiceVisualizerNet.LookOff;
		var style = VoiceVisualizerStyles.Normalize( Superuser.SettingFor( VoiceVisualizerSuperuserModule.KeyStyle, player ) );
		var tint = VoiceVisualizerConfig.NormalizeTint( Superuser.SettingFor( VoiceVisualizerSuperuserModule.KeyTint, player ) );
		var format = VoiceVisualizerConfig.NormalizeFormat( Superuser.SettingFor( VoiceVisualizerSuperuserModule.KeyFormat, player ) );
		if ( style == serverStyle && tint == serverTint && format == serverFormat ) return "";
		return style + ":" + tint + ":" + format;
	}
}
