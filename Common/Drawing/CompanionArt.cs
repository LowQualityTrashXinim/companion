using System.Collections.Generic;
using Godot;

namespace CompanionApp.Common.Drawing;

/// <summary>
/// How a character looks. Every art technique has its own version of this resource,
/// such as <see cref="SpriteSheetArt"/> and <see cref="PuppetArt"/>.
/// Give a companion another character by choosing another art resource in its profile.
/// </summary>
[GlobalClass]
public abstract partial class CompanionArt : Resource
{
	/// <summary>
	/// Where the head is, in the art's pixels. Holding the mouse here pets the companion.
	/// Holding it anywhere else picks the companion up. Leave it empty to use the upper half.
	/// </summary>
	[Export]
	public Rect2 HeadArea { get; set; }

	/// <summary>How close the mouse must be before the companion looks at it. 1 is the companion's own height.</summary>
	[Export]
	public float LookDistance { get; set; } = 1f;

	/// <summary>Turn on for pixel art, so it stays sharp when enlarged.</summary>
	[Export]
	public bool IsPixelArt { get; set; }

	/// <summary>Returns the space the character needs, in the art's pixels.</summary>
	public abstract Vector2I GetSize();

	/// <summary>Creates the node that shows this art.</summary>
	public abstract CompanionDrawing CreateDrawing();

	/// <summary>Looks for mistakes in the art.</summary>
	/// <param name="neededAnimations">The animations the companion cannot do without: idle and its hobbies.</param>
	/// <returns>What is wrong and how to fix it, or null if everything is fine.</returns>
	public abstract string? FindProblem(IEnumerable<StringName> neededAnimations);

	/// <summary>Returns the head area, or the upper half if none was set.</summary>
	public Rect2 GetHeadArea()
	{
		Vector2 size = GetSize();

		return HeadArea.HasArea() ? HeadArea : new Rect2(0f, 0f, size.X, size.Y / 2f);
	}
}
