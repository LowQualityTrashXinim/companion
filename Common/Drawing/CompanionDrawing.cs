using System;
using Godot;

namespace CompanionApp.Common.Drawing;

/// <summary>
/// Shows a character and moves it. Each art technique has its own version.
/// It works in the art's own pixels, counted from the top left corner, and does not know its size on the desktop.
/// </summary>
public abstract partial class CompanionDrawing : Node2D
{
	private float _artHeight = 1f;
	private float _lookDistance = 1f;

	/// <summary>Raised with the new outline, in the art's pixels, when the character needs another shape.</summary>
	public event Action<Vector2[]>? OutlineChanged;

	/// <summary>While on, the head follows the mouse. When turned off, it returns gently.</summary>
	public abstract bool IsPetted { get; set; }

	protected Rect2 HeadArea { get; private set; }

	/// <summary>Where the mouse is in the art, also when it is outside the window.</summary>
	private Vector2 MouseInArt => ToLocal(DisplayServer.MouseGetPosition() - GetWindow().Position);

	/// <summary>Tells the drawing which art it belongs to. Must be called before it is shown.</summary>
	public void Prepare(CompanionArt art)
	{
		_artHeight = Mathf.Max(art.GetSize().Y, 1);
		_lookDistance = art.LookDistance;
		HeadArea = art.GetHeadArea();
	}

	/// <summary>Returns whether the character has pictures or a pose under this name.</summary>
	public abstract bool Has(StringName animation);

	public abstract void Play(StringName animation);

	/// <summary>Finds the direction to the mouse. Its length is 1 at half the character's height away, or more.</summary>
	/// <param name="eyes">Where the character looks from, in the art's pixels.</param>
	/// <returns>Zero if the mouse is too far away to look at.</returns>
	protected Vector2 FindLook(Vector2 eyes)
	{
		Vector2 toMouse = MouseInArt - eyes;

		return toMouse.Length() > _artHeight * _lookDistance
			? Vector2.Zero
			: (toMouse / (_artHeight / 2f)).LimitLength();
	}

	/// <summary>Finds on which side of the head the mouse is: -1 is left, 1 is right.</summary>
	protected float FindPettingSide()
	{
		float fromMiddle = MouseInArt.X - HeadArea.GetCenter().X;

		return Mathf.Clamp(fromMiddle / (HeadArea.Size.X / 2f), -1f, 1f);
	}

	protected void AnnounceOutline(Vector2[] outline)
	{
		OutlineChanged?.Invoke(outline);
	}
}
