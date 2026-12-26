using System;
using Godot;

namespace CompanionApp.Contents.Companions.Profile;

/// <summary>
/// One thing the companion can do, for fun or as work. Add new ones to the companion profile
/// in the Inspector. They appear in the menu without any new code.
/// </summary>
[GlobalClass]
public partial class CompanionHobby : Resource
{
	/// <summary>The name shown in the menu. Every hobby needs a different one.</summary>
	[Export]
	public string Name { get; set; } = "";

	/// <summary>The name of the mode it belongs to. The user can choose another mode in the options.</summary>
	[Export]
	public string ModeName { get; set; } = "Hobby";

	/// <summary>The animation to play, as it is called in the profile's sprite frames.</summary>
	[Export]
	public StringName Animation { get; set; } = "";

	/// <summary>The shortest time it takes. Only used if its mode ends by itself.</summary>
	[Export]
	public int ShortestMinutes { get; set; } = 10;

	/// <summary>The longest time it takes. Only used if its mode ends by itself.</summary>
	[Export]
	public int LongestMinutes { get; set; } = 15;

	/// <summary>One of these is said when it starts.</summary>
	[Export]
	public string[] StartLines { get; set; } = Array.Empty<string>();

	/// <summary>Said when clicked during this hobby. If empty, the general click lines are used.</summary>
	[Export]
	public string[] ClickedLines { get; set; } = Array.Empty<string>();

	/// <summary>Said now and then while busy. The mode decides how often.</summary>
	[Export]
	public Godot.Collections.Array<CompanionComment> Comments { get; set; } = [];
}
