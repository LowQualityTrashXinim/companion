using System;
using Godot;

namespace CompanionApp.Contents.Companions;

/// <summary>
/// One thing the companion likes to do. Add new hobbies to the companion profile
/// in the Inspector. They appear in the menu without any new code.
/// </summary>
[GlobalClass]
public partial class CompanionHobby : Resource
{
	/// <summary>The name shown in the menu.</summary>
	[Export]
	public string Name { get; set; } = "";

	/// <summary>The animation to play, as it is called in the profile's sprite frames.</summary>
	[Export]
	public StringName Animation { get; set; } = "";

	/// <summary>One of these is said when the user picks this hobby.</summary>
	[Export]
	public string[] StartLines { get; set; } = Array.Empty<string>();

	/// <summary>Said when clicked during this hobby. If empty, the general click lines are used.</summary>
	[Export]
	public string[] ClickedLines { get; set; } = Array.Empty<string>();
}
