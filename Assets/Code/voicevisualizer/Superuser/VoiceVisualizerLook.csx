using System.Text.Json.Nodes;

/// <summary>
/// What a player or rank has of their own: whose it is (a Steam ID, or <c>rank:</c> and the rank), and the style and
/// colour, each "" for the server's. Both "" means they have none, as for everyone else in the panel's list.
/// </summary>
public sealed class VoiceVisualizerLook
{
	public const string RankPrefix = "rank:";
	const int LongestName = 48;

	public string Who { get; set; } = "";
	public string Name { get; set; } = "";
	public string Style { get; set; } = "";
	public string Tint { get; set; } = "";

	/// <summary>What a search in the panel looks through, in small letters: the name, and the Steam ID or "rank:".</summary>
	public string Key { get; private set; } = "";

	public bool IsRank => Who.StartsWith( RankPrefix );
	public bool IsSet => Style != "" || Tint != "";

	public JsonObject ToJson()
	{
		var item = new JsonObject();
		item["who"] = JsonValue.Create( Who );
		item["name"] = JsonValue.Create( Name );
		item["style"] = JsonValue.Create( Style );
		item["color"] = JsonValue.Create( Tint );
		return item;
	}

	/// <summary>
	/// One line for the panel, the name last. Superuser refuses answers over 49152 characters, and JSON would write each
	/// letter of a Cyrillic or Chinese name as six.
	/// </summary>
	public static string Line( string who, string style, string tint, string name )
	{
		var shown = (name ?? "").Replace( '\t', ' ' ).Replace( '\n', ' ' );
		if ( shown.Length > LongestName ) shown = shown.Substring( 0, LongestName );
		return who + "\t" + style + "\t" + tint + "\t" + shown;
	}

	/// <summary>Null for a line that isn't one.</summary>
	public static VoiceVisualizerLook FromLine( string line )
	{
		var parts = line.Split( '\t' );
		if ( parts.Length != 4 ) return null;
		var look = new VoiceVisualizerLook();
		look.Who = parts[0];
		look.Style = parts[1];
		look.Tint = parts[2];
		look.Name = parts[3];
		look.Key = parts[3].ToLowerInvariant() + "\n" + parts[0];
		return look;
	}
}
