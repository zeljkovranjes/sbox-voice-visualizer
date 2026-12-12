/// <summary>
/// The Voice Visualizer's block on its page in Superuser's Modules, above its settings and laid out like them, with
/// Superuser's own controls. <b>Preview</b>: the card in the look of everyone or of one rank ("Preview as"), animated
/// by the built-in demo voice, or by Sandbox's recorded NPC voice lines (heard on this machine only) while the speaker
/// button is on. <b>Ranks</b>: one row per rank with its own style, colour and card format (inline, or full: the
/// visualizer across the whole card), "Everyone" by default; a choice is the rank's own value of the setting
/// (<c>/set voicevisualizer.style bars --rank admin</c>), so its members show that look
/// when they talk. Changes go through Superuser with an Undo. Its own file, so it fails alone when Superuser is missing
/// or older than module blocks.
/// </summary>
public sealed class VoiceVisualizerModulePanel : SuperuserModulePanel
{
	const string Everyone = "";
	const string Inherit = "-";
	// The "Preview as" value for everyone (a dropdown's "" means nothing picked)
	const string EveryoneChoice = "*";
	const float GapSeconds = 0.3f;

	Sandbox.UI.Panel _body;
	SuperuserPropertySection _ranksSection;
	SuperuserDropdown _previewAs;
	SuperuserIconButton _play;
	Sandbox.UI.Label _playIcon;
	Sandbox.UI.Label _status;
	VoiceVisualizerCard _card;
	List<string> _ranks = new List<string>();
	Dictionary<string, string> _rankStyles = new Dictionary<string, string>();
	Dictionary<string, string> _rankTints = new Dictionary<string, string>();
	Dictionary<string, string> _rankFormats = new Dictionary<string, string>();
	List<SuperuserPropertyRow> _rows = new List<SuperuserPropertyRow>();
	List<SuperuserDropdown> _rowStyles = new List<SuperuserDropdown>();
	List<SuperuserDropdown> _rowTints = new List<SuperuserDropdown>();
	List<SuperuserDropdown> _rowFormats = new List<SuperuserDropdown>();
	List<string> _rowStyleShown = new List<string>();
	List<string> _rowTintShown = new List<string>();
	List<string> _rowFormatShown = new List<string>();
	VoiceVisualizerSpeakerSample _sample = new VoiceVisualizerSpeakerSample();
	VoiceVisualizerDemoSignal _demo = new VoiceVisualizerDemoSignal();
	VoiceVisualizerClipAnalyzer _analyzer = new VoiceVisualizerClipAnalyzer();
	VoiceVisualizerGlowLod _glowLod = new VoiceVisualizerGlowLod();
	VoiceVisualizerConfig _config = new VoiceVisualizerConfig();
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	SoundHandle _sound;
	string _previewRank = Everyone;
	string _previewShown = "";
	int _version = -1;
	int _stamp = -1;
	bool _playing;
	float _waitUntil;
	float _clock;
	int _line;

	public override string Module() => "voicevisualizer";

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		_query.List = VoiceVisualizerSuperuserModule.RanksList;

		var preview = body.AddChild( new SuperuserPropertySection( "Preview", true ) );
		BuildStage( preview.Content );
		var asRow = preview.Add( new SuperuserPropertyRow( "Preview as", "choice" ) );
		asRow.SetTip( "Whose look the preview shows: the server's, or a rank's own." );
		_previewAs = asRow.AddDropdown();
		MakePreviewChoices();

		_ranksSection = body.AddChild( new SuperuserPropertySection( "Ranks", true ) );
		_ranksSection.SetTip( "A rank's own style, colour and card format show on its members' cards when they talk. Everyone: the Display settings below." );
		_status = _ranksSection.Content.AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "row-hint" );
	}

	// The card centred in a dark well, the speaker icon button at its left, inset like the rows under it
	void BuildStage( Sandbox.UI.Panel parent )
	{
		var stage = parent.AddChild<Sandbox.UI.Panel>();
		stage.Style.FlexDirection = FlexDirection.Row;
		stage.Style.FlexShrink = 0f;
		stage.Style.Height = Length.Pixels( 104f );
		stage.Style.MarginLeft = Length.Pixels( 4f );
		stage.Style.MarginRight = Length.Pixels( 4f );
		stage.Style.MarginBottom = Length.Pixels( 4f );
		stage.Style.PaddingLeft = Length.Pixels( 4f );
		stage.Style.PaddingTop = Length.Pixels( 4f );
		stage.Style.PaddingRight = Length.Pixels( 32f );
		stage.Style.BackgroundColor = VoiceVisualizerPalette.SurfaceWell();

		// Superuser's icon button; its glyph font has no speaker, so the glyph is Material Icons'
		System.Action toggle = Toggle;
		_play = stage.AddChild( new SuperuserIconButton( "", PlayName, "", toggle ) );
		_play.Style.FlexShrink = 0f;
		// In place of its own (empty) glyph, so the icon sits centred in the button's hover tone
		_play.DeleteChildren( true );
		_playIcon = _play.AddChild( new Sandbox.UI.Label( "volume_up" ) );
		_playIcon.Style.FontFamily = "Material Icons";
		_playIcon.Style.FontSize = Length.Pixels( 16f );
		_playIcon.Style.Width = Length.Pixels( 16f );
		_playIcon.Style.Height = Length.Pixels( 16f );

		var holder = stage.AddChild<Sandbox.UI.Panel>();
		holder.Style.FlexGrow = 1f;
		holder.Style.AlignItems = Align.Center;
		holder.Style.JustifyContent = Justify.Center;
		_card = new VoiceVisualizerCard( holder );
	}

	const string PlayName = "Play voice: recorded lines through the preview, only you hear them";

	void MakePreviewChoices()
	{
		_previewAs.ClearChoices();
		_previewAs.Add( EveryoneChoice, "Everyone" );
		for ( var i = 0; i < _ranks.Count; i++ ) _previewAs.Add( _ranks[i], _ranks[i] );
		_previewAs.Set( _previewRank == Everyone ? EveryoneChoice : _previewRank, false );
	}

	// One row per rank: its name, then its style, colour and format ("Everyone" first)
	void MakeRows()
	{
		for ( var i = 0; i < _rows.Count; i++ ) _rows[i].Delete( true );
		_ranksSection.Rows.Clear();
		_rows.Clear();
		_rowStyles.Clear();
		_rowTints.Clear();
		_rowFormats.Clear();
		_rowStyleShown.Clear();
		_rowTintShown.Clear();
		_rowFormatShown.Clear();

		var styles = VoiceVisualizerStyles.ChoiceList.Split( ',' );
		var tints = VoiceVisualizerConfig.TintChoices.Split( ',' );
		for ( var r = 0; r < _ranks.Count; r++ )
		{
			var row = _ranksSection.Add( new SuperuserPropertyRow( _ranks[r], "look" ) );
			row.SetTip( "The " + _ranks[r] + " rank's own style, colour and card format." );
			// The three dropdowns share the control side of the row, side by side
			var pair = row.AddControl( new Sandbox.UI.Panel() );
			pair.Style.FlexGrow = 1f;
			pair.Style.FlexBasis = Length.Pixels( 0f );
			pair.Style.FlexDirection = FlexDirection.Row;
			pair.Style.ColumnGap = Length.Pixels( 4f );
			var style = Half( pair );
			style.Default = Inherit;
			style.Add( Inherit, "Everyone" );
			for ( var i = 0; i < styles.Length; i++ ) style.AddWithHint( styles[i], styles[i], VoiceVisualizerStyles.Describe( styles[i] ) );
			var tint = Half( pair );
			tint.Default = Inherit;
			tint.Add( Inherit, "Everyone" );
			for ( var i = 0; i < tints.Length; i++ ) tint.Add( tints[i], tints[i] );
			var format = Half( pair );
			format.Default = Inherit;
			format.Add( Inherit, "Everyone" );
			format.AddWithHint( VoiceVisualizerConfig.FormatInline, "inline", "The visualizer beside the name" );
			format.AddWithHint( VoiceVisualizerConfig.FormatFull, "full", "The visualizer across the whole card" );
			_rows.Add( row );
			_rowStyles.Add( style );
			_rowTints.Add( tint );
			_rowFormats.Add( format );
			_rowStyleShown.Add( "" );
			_rowTintShown.Add( "" );
			_rowFormatShown.Add( "" );
		}

		// The hint stays under the rows
		var text = _status.Text;
		_status.Delete( true );
		_status = _ranksSection.Content.AddChild( new Sandbox.UI.Label( text ) );
		_status.AddClass( "row-hint" );
	}

	// A row's dropdown taking its share of the control side (mono, like a row's own)
	static SuperuserDropdown Half( Sandbox.UI.Panel pair )
	{
		var dropdown = pair.AddChild( new SuperuserDropdown() );
		dropdown.Mono = true;
		dropdown.Style.FlexGrow = 1f;
		dropdown.Style.FlexBasis = Length.Pixels( 0f );
		dropdown.Style.MinWidth = Length.Pixels( 60f );
		return dropdown;
	}

	public override void Hidden()
	{
		Stop();
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		if ( data is not null ) ReadRanks( data );
		var net = VoiceVisualizerNet.Find( Game.ActiveScene );
		var server = net is not null ? net.CurrentConfig() : new VoiceVisualizerConfig();
		PollRows();
		ShowPreview( server );
		Animate();
	}

	// ---- The ranks

	// The ranks and their own values, asked of the module when the menu data moves
	void ReadRanks( SuperuserMenuData data )
	{
		if ( data.Version() == _version ) return;
		_version = data.Version();
		var page = data.Page( _query );
		if ( page is null || page.Stamp == _stamp ) return;
		_stamp = page.Stamp;
		if ( page.State == "failed" )
		{
			_status.Text = page.Problem != "" ? page.Problem : "The server couldn't send the ranks.";
			return;
		}

		if ( page.State != "ok" ) return;
		_status.Text = "";
		var ranks = new List<string>();
		_rankStyles.Clear();
		_rankTints.Clear();
		_rankFormats.Clear();
		for ( var i = 0; i < page.Items.Count; i++ )
		{
			var item = page.Items[i] as JsonObject;
			if ( item is null ) continue;
			var rank = Text( item, "rank" );
			if ( rank == "" ) continue;
			ranks.Add( rank );
			_rankStyles[rank] = Text( item, "style" );
			_rankTints[rank] = Text( item, "color" );
			_rankFormats[rank] = Text( item, "format" );
		}

		if ( string.Join( ",", ranks ) != string.Join( ",", _ranks ) )
		{
			_ranks = ranks;
			if ( _previewRank != Everyone && !_ranks.Contains( _previewRank ) ) _previewRank = Everyone;
			MakeRows();
			MakePreviewChoices();
		}

		// The rows follow the host's values
		for ( var r = 0; r < _ranks.Count; r++ )
		{
			_rowStyleShown[r] = Own( _rankStyles, _ranks[r] );
			_rowTintShown[r] = Own( _rankTints, _ranks[r] );
			_rowFormatShown[r] = Own( _rankFormats, _ranks[r] );
			_rowStyles[r].Set( _rowStyleShown[r], false );
			_rowTints[r].Set( _rowTintShown[r], false );
			_rowFormats[r].Set( _rowFormatShown[r], false );
		}

		_previewShown = "";
	}

	static string Text( JsonObject item, string name )
	{
		if ( !item.ContainsKey( name ) || item[name] is null ) return "";
		return item[name].ToString();
	}

	// A rank's own value, or "Everyone"
	static string Own( Dictionary<string, string> values, string rank )
	{
		var value = values.ContainsKey( rank ) ? values[rank] : "";
		return value == "" ? Inherit : value;
	}

	// Scripts read the dropdowns' picks once a frame; a pick that differs from the host's value goes to it
	void PollRows()
	{
		var picked = _previewAs.Value == EveryoneChoice ? Everyone : _previewAs.Value;
		if ( _previewAs.Value != "" && picked != _previewRank )
		{
			_previewRank = picked;
			_previewShown = "";
		}

		for ( var r = 0; r < _rows.Count; r++ )
		{
			if ( _rowStyles[r].Value != "" && _rowStyles[r].Value != _rowStyleShown[r] )
			{
				var was = _rowStyleShown[r];
				_rowStyleShown[r] = _rowStyles[r].Value;
				Pick( _ranks[r], VoiceVisualizerSuperuserModule.KeyStyle, "style", _rowStyles[r].Value, was );
			}

			if ( _rowTints[r].Value != "" && _rowTints[r].Value != _rowTintShown[r] )
			{
				var was = _rowTintShown[r];
				_rowTintShown[r] = _rowTints[r].Value;
				Pick( _ranks[r], VoiceVisualizerSuperuserModule.KeyTint, "colour", _rowTints[r].Value, was );
			}

			if ( _rowFormats[r].Value != "" && _rowFormats[r].Value != _rowFormatShown[r] )
			{
				var was = _rowFormatShown[r];
				_rowFormatShown[r] = _rowFormats[r].Value;
				Pick( _ranks[r], VoiceVisualizerSuperuserModule.KeyFormat, "format", _rowFormats[r].Value, was );
			}
		}
	}

	// The rank's own value (or none, for "Everyone") with --rank; the preview turns to that rank
	void Pick( string rank, string key, string label, string value, string was )
	{
		_previewRank = rank;
		_previewAs.Set( rank, false );
		_previewShown = "";
		var flag = " --rank " + rank;
		var line = value == Inherit ? "reset " + key + flag : "set " + key + " " + value + flag;
		var undo = was == Inherit ? "reset " + key + flag : "set " + key + " " + was + flag;
		var done = value == Inherit ? $"{rank} uses everyone's {label}" : $"Voice visualizer {label} for {rank}: {value}";
		SuperuserMenuSections.Change( _body, line, done, undo );
	}

	// ---- The preview

	// The previewed look over the server's other settings, rebuilt only when it changed
	void ShowPreview( VoiceVisualizerConfig server )
	{
		var r = _ranks.IndexOf( _previewRank );
		var ownStyle = r >= 0 && _rowStyleShown[r] != Inherit ? _rowStyleShown[r] : "";
		var ownTint = r >= 0 && _rowTintShown[r] != Inherit ? _rowTintShown[r] : "";
		var ownFormat = r >= 0 && _rowFormatShown[r] != Inherit ? _rowFormatShown[r] : "";
		var style = ownStyle != "" ? ownStyle : server.Style;
		var tint = ownTint != "" ? ownTint : server.Tint;
		var format = ownFormat != "" ? ownFormat : server.Format;
		var key = _previewRank + "|" + style + "|" + tint + "|" + format + "|" + server.Glow;
		if ( key == _previewShown ) return;
		_previewShown = key;
		_config = server.Clone();
		_config.Style = style;
		_config.Tint = tint;
		_config.Format = format;
		_config.Enabled = true;
		_config.Scale = VoiceVisualizerConfig.MaxScale;
		_config.Clamp();
		_sample.DisplayName = _previewRank == Everyone ? "Everyone" : _previewRank;
	}

	/// <summary>The speaker button: recorded audio on, or back to the silent demo voice.</summary>
	public void Toggle()
	{
		if ( _playing ) Stop();
		else Start();
	}

	void Animate()
	{
		var dt = Time.Delta;
		_clock += dt;
		_glowLod.Observe( dt );
		var local = Connection.Local;
		_sample.SteamId = local is not null ? local.SteamId.ToString() : "";
		_sample.IsDemo = true;

		if ( _playing )
		{
			// One recorded line after another, with a short pause between them
			if ( _sound is null || !_sound.IsValid() || _sound.IsStopped )
			{
				if ( _waitUntil <= 0f ) _waitUntil = RealTime.Now + GapSeconds;
				if ( RealTime.Now >= _waitUntil ) PlayNextLine();
			}

			var live = _sound is not null && _sound.IsValid() && !_sound.IsStopped;
			_sample.Amplitude = live ? _sound.Amplitude : 0f;
			_sample.Visemes = live ? _analyzer.Measure( _sound ) : null;
			_sample.LaughterScore = 0f;
		}
		else
		{
			_sample.Amplitude = _demo.Sample( _clock );
			_sample.Visemes = _demo.Visemes;
			_sample.LaughterScore = _demo.LaughterScore;
		}

		_card.UpdateSpeaker( _sample, _config, dt, RealTime.Now, false, true, _glowLod.Level( _config.Glow ), "" );
	}

	void Start()
	{
		_playing = true;
		_line = 0;
		_waitUntil = 0f;
		_card.Waveform.Reset();
		_play.Active = true;
		_playIcon.Text = "volume_off";
		_play.Rename( "Stop the voice" );
		PlayNextLine();
	}

	void Stop()
	{
		if ( _sound is not null && _sound.IsValid() ) _sound.Stop( 0f );
		_sound = null;
		if ( !_playing ) return;
		_playing = false;
		_play.Active = false;
		_playIcon.Text = "volume_up";
		_play.Rename( PlayName );
	}

	void PlayNextLine()
	{
		_waitUntil = 0f;
		if ( _sound is not null && _sound.IsValid() ) _sound.Stop( 0f );
		_sound = Sound.Play( Line( _line ), null );
		_line++;
		if ( _sound is null ) return;
		_sound.ListenLocal = true;
		_sound.SpacialBlend = 0f;
	}

	// Sandbox's NPC voice lines (each event picks one of its recordings at random)
	static string Line( int index )
	{
		var i = index % 5;
		if ( i == 1 ) return "sounds/npc/darren/follow.sound";
		if ( i == 2 ) return "sounds/npc/darren/stay.sound";
		if ( i == 3 ) return "sounds/npc/darren/scared.sound";
		if ( i == 4 ) return "sounds/npc/darren/stuck.sound";
		return "sounds/npc/darren/idle.sound";
	}
}
