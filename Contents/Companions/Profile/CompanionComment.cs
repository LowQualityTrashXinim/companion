using Godot;

namespace CompanionApp.Contents.Companions.Profile;

/// <summary>Something the companion can say while it is busy.</summary>
[GlobalClass]
public partial class CompanionComment : Resource
{
	[Export]
	public string Line { get; set; } = "";

	/// <summary>Played while the comment is shown. Leave empty to simply carry on with the activity.</summary>
	[Export]
	public StringName Animation { get; set; } = "";
}
