using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CompanionApp.Common.Drawing;

/// <summary>A character drawn picture by picture. Simple to make, and the best choice for pixel art.</summary>
[GlobalClass]
public partial class SpriteSheetArt : CompanionArt
{
	/// <summary>Add this to an animation's name to give it pupils that follow the mouse.</summary>
	public const string PupilsSuffix = "_pupils";

	/// <summary>All animations. Each one has its own speed, set in Godot's SpriteFrames editor.</summary>
	[Export]
	public SpriteFrames Frames { get; set; } = null!;

	/// <summary>How far the pupils can move from their drawn position, in the art's pixels.</summary>
	[Export]
	public float PupilReach { get; set; } = 5f;

	[Export]
	public float PupilSpeed { get; set; } = 40f;

	/// <summary>How far the head follows the mouse to each side during petting, in the art's pixels. 0 turns it off.</summary>
	[Export]
	public float HeadSway { get; set; } = 28f;

	/// <summary>How quickly the head follows the mouse. Higher is quicker.</summary>
	[Export]
	public float SwaySpeed { get; set; } = 9f;

	/// <summary>Returns the size of the largest picture.</summary>
	public override Vector2I GetSize()
	{
		Vector2 largestSize = Vector2.One;

		foreach (string animation in Frames.GetAnimationNames())
		{
			for (int i = 0; i < Frames.GetFrameCount(animation); i++)
			{
				Texture2D? texture = Frames.GetFrameTexture(animation, i);
				largestSize = largestSize.Max(texture?.GetSize() ?? Vector2.One);
			}
		}

		return (Vector2I)largestSize;
	}

	public override CompanionDrawing CreateDrawing()
	{
		return new SpriteSheetDrawing(this);
	}

	public override string? FindProblem(IEnumerable<StringName> neededAnimations)
	{
		if (Frames == null)
		{
			return "The companion's art has no sprite frames. Set 'Frames' in the Inspector.";
		}

		StringName? brokenAnimation = neededAnimations.FirstOrDefault(name => !HasPictures(name));

		return brokenAnimation == null
			? null
			: $"The companion profile uses the animation '{brokenAnimation}', but its sprite frames have no pictures under that name.";
	}

	/// <summary>Returns whether there is an animation with this name that is not empty.</summary>
	public bool HasPictures(StringName animation)
	{
		return Frames.HasAnimation(animation) && Frames.GetFrameCount(animation) > 0;
	}
}
