using System;
using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Common.Drawing;

/// <summary>
/// Shows the companion at the right size. The rest of the app only asks it to play an animation by name.
/// How the character is drawn is decided by its art, so a new art technique needs no change here.
/// </summary>
public partial class CompanionView : Node2D
{
	private CompanionDrawing? _drawing;
	private Vector2[] _outline = [];
	private Rect2 _headArea;
	private int _artHeight = 1;

	/// <summary>Raised with the new outline, in window pixels, when the animation or the size changes.</summary>
	public event Action<Vector2[]>? OutlineChanged;

	/// <summary>Extra space around the art that still belongs to the companion, in window pixels.</summary>
	[Export]
	public float OutlineMargin { get; set; } = 6f;

	/// <summary>While on, the head leans towards the mouse. When turned off, it returns gently.</summary>
	public bool IsSwaying
	{
		get => _drawing?.IsPetted ?? false;
		set
		{
			if (_drawing != null)
			{
				_drawing.IsPetted = value;
			}
		}
	}

	/// <summary>How many window pixels one pixel of the art takes up.</summary>
	private float ArtScale => GetViewportRect().Size.Y / _artHeight;

	public override void _Ready()
	{
		GetViewport().SizeChanged += FitToWindow;
	}

	public override void _ExitTree()
	{
		GetViewport().SizeChanged -= FitToWindow;
	}

	/// <param name="windowPosition">A position in window pixels.</param>
	public bool IsOnHead(Vector2 windowPosition)
	{
		return _headArea.HasPoint(windowPosition / ArtScale);
	}

	/// <summary>Shows a character. Replaces the one that was shown before.</summary>
	public void SetArt(CompanionArt art)
	{
		_drawing?.QueueFree();

		_artHeight = Mathf.Max(art.GetSize().Y, 1);
		_headArea = art.GetHeadArea();

		_drawing = art.CreateDrawing();
		_drawing.Prepare(art);
		_drawing.TextureFilter = art.IsPixelArt ? TextureFilterEnum.Nearest : TextureFilterEnum.LinearWithMipmaps;
		_drawing.OutlineChanged += ShowOutline;
		AddChild(_drawing);

		FitToWindow();
	}

	/// <summary>Returns whether the character that is shown has this animation.</summary>
	public bool Has(StringName animation)
	{
		return !animation.IsEmpty && _drawing?.Has(animation) == true;
	}

	public void Play(StringName animation)
	{
		_drawing?.Play(animation);
	}

	private void FitToWindow()
	{
		Scale = new Vector2(ArtScale, ArtScale);
		AnnounceOutline();
	}

	private void ShowOutline(Vector2[] artOutline)
	{
		_outline = artOutline;
		AnnounceOutline();
	}

	private void AnnounceOutline()
	{
		if (_outline.Length > 0)
		{
			Vector2[] windowOutline = new Transform2D(0f, Scale, 0f, Vector2.Zero) * _outline;
			OutlineChanged?.Invoke(SpriteOutline.Grow(windowOutline, OutlineMargin));
		}
	}
}
