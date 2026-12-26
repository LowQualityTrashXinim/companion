using Godot;

namespace CompanionApp.Contents.Companions.Profile;

/// <summary>
/// A set of rules for how the companion behaves during an activity, such as "Hobby" or "Work".
/// The profile holds the built-in modes. Users can change them and add their own in the options.
/// </summary>
[GlobalClass]
public partial class CompanionMode : Resource
{
	[Export]
	public string Name { get; set; } = "";

	/// <summary>On: the activity ends after its own time. Off: it lasts until the user says they are done.</summary>
	[Export]
	public bool EndsByItself { get; set; } = true;

	/// <summary>Whether the companion may choose activities of this mode by itself.</summary>
	[Export]
	public bool CanStartByItself { get; set; } = true;

	/// <summary>The shortest time between two comments. 0 or less turns comments off.</summary>
	[Export]
	public int ShortestCommentMinutes { get; set; } = 5;

	/// <summary>The longest time between two comments. 0 or less turns comments off.</summary>
	[Export]
	public int LongestCommentMinutes { get; set; } = 10;

	public bool HasComments => ShortestCommentMinutes > 0 && LongestCommentMinutes > 0;
}
