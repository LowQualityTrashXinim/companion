using System;
using System.Collections.Generic;
using System.Linq;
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
	/// <summary>Add this to an animation's name to give it pupils that follow the mouse.</summary>
	public const string PupilsSuffix = "_pupils";

	[ExportGroup("Art")]

	/// <summary>All animations. Each one has its own speed, set in Godot's SpriteFrames editor.</summary>
	[Export]
	public SpriteFrames Frames { get; set; } = null!;

	/// <summary>How tall one frame is on the desktop at 100% size, whatever size it was drawn at.</summary>
	[Export]
	public int HeightOnScreen { get; set; } = 320;

	/// <summary>Turn on for pixel art, so it stays sharp when enlarged.</summary>
	[Export]
	public bool IsPixelArt { get; set; }

	[Export]
	public StringName IdleAnimation { get; set; } = "idle";

	/// <summary>Played while talking. Leave empty to keep the current animation instead.</summary>
	[Export]
	public StringName TalkAnimation { get; set; } = "talk";

	/// <summary>Played while the user picks the companion up and moves it. Leave empty for no change.</summary>
	[Export]
	public StringName DraggedAnimation { get; set; } = "dragged";

	/// <summary>Played while the user holds the mouse on the head. Leave empty to play the talk animation.</summary>
	[Export]
	public StringName PettedAnimation { get; set; } = "petted";

	/// <summary>
	/// Where the head is, in the pixels of one frame. Holding the mouse here pets the companion.
	/// Holding it anywhere else picks the companion up. Leave it empty to use the upper half.
	/// </summary>
	[Export]
	public Rect2 HeadArea { get; set; }

	/// <summary>How far the head follows the mouse to each side during petting, in the art's pixels. 0 turns it off.</summary>
	[Export]
	public float HeadSway { get; set; } = 28f;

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
		if (Frames == null)
		{
			return "The companion profile has no sprite frames. Set 'Frames' in the Inspector.";
		}

		if (HeightOnScreen <= 0)
		{
			return "The companion profile's 'Height On Screen' must be more than 0.";
		}

		if (Hobbies.Any(hobby => hobby == null))
		{
			return "The companion profile has an empty entry in 'Hobbies'. Fill it in or remove it.";
		}

		if (FindActivityProblem() is string problem)
		{
			return problem;
		}

		StringName? brokenAnimation = GetUsedAnimations().FirstOrDefault(name => !HasFrames(name));

		return brokenAnimation == null
			? null
			: $"The companion profile uses the animation '{brokenAnimation}', but its sprite frames have no pictures under that name.";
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

	/// <summary>Returns the size of the largest frame, which is the space the companion needs.</summary>
	public Vector2I GetFrameSize()
	{
		Vector2 largestSize = Vector2.One;

		foreach (StringName animation in GetUsedAnimations())
		{
			for (int i = 0; i < Frames.GetFrameCount(animation); i++)
			{
				Texture2D? texture = Frames.GetFrameTexture(animation, i);
				largestSize = largestSize.Max(texture?.GetSize() ?? Vector2.One);
			}
		}

		return (Vector2I)largestSize;
	}

	/// <summary>Returns how much space one frame takes up on the desktop at 100% size.</summary>
	public Vector2I GetSizeOnScreen()
	{
		Vector2 frameSize = GetFrameSize();

		return (Vector2I)(frameSize * (HeightOnScreen / frameSize.Y)).Round();
	}

	private IEnumerable<StringName> GetUsedAnimations()
	{
		yield return IdleAnimation;

		if (!TalkAnimation.IsEmpty)
		{
			yield return TalkAnimation;
		}

		if (!DraggedAnimation.IsEmpty)
		{
			yield return DraggedAnimation;
		}

		if (!PettedAnimation.IsEmpty)
		{
			yield return PettedAnimation;
		}

		foreach (CompanionHobby hobby in Hobbies)
		{
			yield return hobby.Animation;

			foreach (CompanionComment comment in hobby.Comments.Where(comment => !comment.Animation.IsEmpty))
			{
				yield return comment.Animation;
			}
		}
	}

	private bool HasFrames(StringName animation)
	{
		return Frames.HasAnimation(animation) && Frames.GetFrameCount(animation) > 0;
	}
}
