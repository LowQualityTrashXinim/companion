using System;
using System.Collections.Generic;
using System.Linq;
using CompanionApp.Common.Drawing;
using Godot;

namespace CompanionApp.Contents.Companions.Profile;

/// <summary>
/// Everything that makes this companion who it is: its art, hobbies and lines.
/// To make a different companion, edit companion_profile.tres in the Inspector.
/// No code needs to change.
/// </summary>
[GlobalClass]
public partial class CompanionProfile : Resource
{
	/// <summary>The character. Choose another art resource here to give the companion another look.</summary>
	[Export]
	public CompanionArt Art { get; set; } = null!;

	/// <summary>How tall the character is on the desktop at 100% size, whatever size it was drawn at.</summary>
	[Export]
	public int HeightOnScreen { get; set; } = 320;

	[ExportGroup("Animations")]

	[Export]
	public StringName IdleAnimation { get; set; } = "idle";

	/// <summary>Played while talking. Leave empty to keep the current animation instead. The same happens if the character does not have it.</summary>
	[Export]
	public StringName TalkAnimation { get; set; } = "talk";

	/// <summary>Played while the user picks the companion up and moves it. Leave empty for no change.</summary>
	[Export]
	public StringName DraggedAnimation { get; set; } = "dragged";

	/// <summary>
	/// Played while the user holds the mouse on the head. Leave empty to play the talk animation.
	/// During a hobby the companion keeps the hobby animation instead.
	/// </summary>
	[Export]
	public StringName PettedAnimation { get; set; } = "petted";

	[ExportGroup("Activities")]

	/// <summary>The built-in modes, such as Hobby and Work. The user can change them and add more.</summary>
	[Export]
	public Godot.Collections.Array<CompanionMode> Modes { get; set; } = [];

	[Export]
	public Godot.Collections.Array<CompanionHobby> Hobbies { get; set; } = [];

	/// <summary>
	/// How long the companion must be left idle before it may start a hobby by itself.
	/// A random 1 to 3 minutes is added. 0 turns this off. The user can choose another time.
	/// </summary>
	[Export]
	public int HobbyStartMinutes { get; set; } = 10;

	/// <summary>Whether the companion needs a moment to finish after the user is done. The user can change this.</summary>
	[Export]
	public bool HasFinishDelay { get; set; } = true;

	[Export]
	public int ShortestFinishSeconds { get; set; } = 3;

	[Export]
	public int LongestFinishSeconds { get; set; } = 6;

	[ExportGroup("Dialog")]

	/// <summary>Said when the user switches the companion back to idle.</summary>
	[Export]
	public string[] IdleStartLines { get; set; } = Array.Empty<string>();

	[Export]
	public string[] ClickedLines { get; set; } = Array.Empty<string>();

	[Export]
	public string[] PettedLines { get; set; } = Array.Empty<string>();

	/// <summary>Said when the user picks the companion up.</summary>
	[Export]
	public string[] DraggedLines { get; set; } = Array.Empty<string>();

	/// <summary>Said when the user is done with their work, while the companion still needs a moment.</summary>
	[Export]
	public string[] AlmostDoneLines { get; set; } = Array.Empty<string>();

	/// <summary>Said when the companion has finished its work too.</summary>
	[Export]
	public string[] DoneLines { get; set; } = Array.Empty<string>();

	/// <summary>Said when the companion was left idle for a long time.</summary>
	[Export]
	public string[] LongIdleLines { get; set; } = Array.Empty<string>();

	/// <summary>
	/// How long the companion must be left idle before it speaks up. 0 turns this off.
	/// This is only the default: the user can choose another time in the options.
	/// </summary>
	[Export]
	public int LongIdleMinutes { get; set; } = 10;

	/// <summary>Looks for mistakes in the profile.</summary>
	/// <returns>What is wrong and how to fix it, or null if everything is fine.</returns>
	public string? FindProblem()
	{
		if (Art == null)
		{
			return "The companion profile has no art. Set 'Art' in the Inspector.";
		}

		if (HeightOnScreen <= 0)
		{
			return "The companion profile's 'Height On Screen' must be more than 0.";
		}

		if (Hobbies.Any(hobby => hobby == null))
		{
			return "The companion profile has an empty entry in 'Hobbies'. Fill it in or remove it.";
		}

		return FindActivityProblem() ?? Art.FindProblem(GetNeededAnimations());
	}

	private string? FindActivityProblem()
	{
		if (Modes.Count == 0 || Modes.Any(mode => mode == null || mode.Name.Length == 0))
		{
			return "The companion profile needs at least one entry in 'Modes', and every mode needs a name.";
		}

		if (Hobbies.Select(hobby => hobby.Name).Distinct().Count() != Hobbies.Count)
		{
			return "Two hobbies in the companion profile have the same name. Every hobby needs a different one.";
		}

		foreach (CompanionHobby hobby in Hobbies)
		{
			if (Modes.All(mode => mode.Name != hobby.ModeName))
			{
				return $"The hobby '{hobby.Name}' uses the mode '{hobby.ModeName}', which is not in the profile's 'Modes'.";
			}

			if (hobby.Comments.Any(comment => comment == null))
			{
				return $"The hobby '{hobby.Name}' has an empty entry in 'Comments'. Fill it in or remove it.";
			}
		}

		return null;
	}

	/// <summary>Returns how much space the character takes up on the desktop at 100% size.</summary>
	public Vector2I GetSizeOnScreen()
	{
		Vector2 artSize = Art.GetSize();

		return (Vector2I)(artSize * (HeightOnScreen / artSize.Y)).Round();
	}

	/// <summary>
	/// Returns the animations a character may leave out: for talking, being picked up, being petted and comments.
	/// The companion then keeps the animation it is already playing.
	/// </summary>
	public IEnumerable<StringName> GetOptionalAnimations()
	{
		return Hobbies
			.SelectMany(hobby => hobby.Comments)
			.Select(comment => comment.Animation)
			.Concat([TalkAnimation, DraggedAnimation, PettedAnimation])
			.Where(animation => !animation.IsEmpty)
			.Distinct();
	}

	private IEnumerable<StringName> GetNeededAnimations()
	{
		return Hobbies.Select(hobby => hobby.Animation).Prepend(IdleAnimation);
	}
}
