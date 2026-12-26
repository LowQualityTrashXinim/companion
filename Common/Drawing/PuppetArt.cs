using System.Collections.Generic;
using Godot;

namespace CompanionApp.Common.Drawing;

/// <summary>A character made of separate parts that move live. The best choice for detailed characters.</summary>
[GlobalClass]
public partial class PuppetArt : CompanionArt
{
	/// <summary>The character's scene. Its first node must have the Puppet script.</summary>
	[Export]
	public PackedScene Scene { get; set; } = null!;

	/// <summary>
	/// The space the character needs, in the art's pixels. Leave room at the sides for hair and arms,
	/// because nothing can be drawn outside of it.
	/// </summary>
	[Export]
	public Vector2I Size { get; set; } = new(600, 900);

	public override Vector2I GetSize()
	{
		return Size;
	}

	public override CompanionDrawing CreateDrawing()
	{
		return Scene.Instantiate<Puppet>();
	}

	/// <remarks>A puppet without a pose for a hobby simply shows its idle pose, so that is not a mistake.</remarks>
	public override string? FindProblem(IEnumerable<StringName> neededAnimations)
	{
		if (Scene == null)
		{
			return "The companion's art has no puppet scene. Set 'Scene' in the Inspector.";
		}

		if (Size.X <= 0 || Size.Y <= 0)
		{
			return "The puppet's 'Size' must be more than 0.";
		}

		Node? root = Scene.InstantiateOrNull<Node>();
		bool isPuppet = root is Puppet;
		root?.Free();

		return isPuppet
			? null
			: $"The scene '{Scene.ResourcePath}' is not a puppet. Attach the Puppet script to its first node.";
	}
}
