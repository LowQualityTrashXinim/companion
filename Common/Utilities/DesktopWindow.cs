using Godot;

namespace CompanionApp.Common.Utilities;

/// <summary>
/// Makes the app's window behave like something that lives on the desktop:
/// it can float above other windows, be resized and hidden, always stays reachable
/// on a screen, and lets clicks outside a given area reach whatever is underneath.
/// </summary>
/// <remarks>
/// The borderless and transparent look is set in Project Settings > Display > Window,
/// because the window must already have it when it first appears.
/// </remarks>
public partial class DesktopWindow : Node
{
	private const double LostWindowCheckSeconds = 5.0;

	private Vector2I _normalSize;

	/// <summary>Gap in pixels between the window and the screen edges in the starting corner.</summary>
	[Export]
	public int ScreenMargin { get; set; } = 24;

	public bool FloatsAboveOtherWindows
	{
		get => GetWindow().AlwaysOnTop;
		set => GetWindow().AlwaysOnTop = value;
	}

	public Vector2I Position => GetWindow().Position;

	/// <summary>The space the window takes up on the desktop, in screen pixels.</summary>
	public Rect2I Area => new(GetWindow().Position, GetWindow().Size);

	/// <summary>The part of the nearest screen that is not covered by the taskbar.</summary>
	public Rect2I ScreenArea => FindNearestScreen(Area.GetCenter());

	public bool IsHidden => GetWindow().Mode == Window.ModeEnum.Minimized;

	public override void _Ready()
	{
		Window window = GetWindow();
		_normalSize = window.Size;

		// Resizing the window must not stretch menus and pop-ups with it. The art scales itself.
		window.ContentScaleMode = Window.ContentScaleModeEnum.Disabled;

		AddLostWindowCheck();
	}

	/// <summary>
	/// Sets the only area that reacts to the mouse.
	/// On Windows, nothing outside this area is drawn either,
	/// so it must be slightly larger than the visible art.
	/// </summary>
	/// <param name="outline">Corner points of the area, in window pixels.</param>
	public void SetClickArea(Vector2[] outline)
	{
		GetWindow().MousePassthroughPolygon = outline;
	}

	/// <summary>Sets how large the window is at a scale of 1. Call <see cref="SetScale"/> afterwards.</summary>
	public void SetNormalSize(Vector2I size)
	{
		_normalSize = size;
	}

	/// <summary>Resizes the window. Its bottom center stays in place, like feet on the ground.</summary>
	/// <param name="scale">1 is the normal size, 1.5 is one and a half times as large.</param>
	public void SetScale(float scale)
	{
		Window window = GetWindow();
		Vector2I oldSize = window.Size;
		Vector2I newSize = (Vector2I)((Vector2)_normalSize * scale).Round();
		Vector2I growth = newSize - oldSize;

		window.Size = newSize;
		window.Position -= new Vector2I(growth.X / 2, growth.Y);
	}

	public void MoveTo(Vector2I position)
	{
		GetWindow().Position = position;
	}

	/// <summary>Places the window above the taskbar, at the bottom right of the main screen.</summary>
	public void MoveToStartingCorner()
	{
		Window window = GetWindow();
		Rect2I screen = DisplayServer.ScreenGetUsableRect(DisplayServer.GetPrimaryScreen());

		window.Position = screen.End - window.Size - new Vector2I(ScreenMargin, ScreenMargin);
	}

	/// <summary>Moves the window just enough to be fully visible on the nearest screen.</summary>
	public void KeepOnScreen()
	{
		Window window = GetWindow();
		Rect2I screen = ScreenArea;

		// If the window is larger than the screen, its top left corner stays visible.
		Vector2I lowestPosition = screen.Position;
		Vector2I highestPosition = (screen.End - window.Size).Max(lowestPosition);
		Vector2I position = window.Position.Clamp(lowestPosition, highestPosition);

		if (position != window.Position)
		{
			window.Position = position;
		}
	}

	/// <summary>
	/// Hides the window. Godot cannot fully hide an app's main window, so it is minimized,
	/// which also stops it from drawing.
	/// </summary>
	public void HideWindow()
	{
		GetWindow().Mode = Window.ModeEnum.Minimized;
	}

	public void ShowWindow()
	{
		if (IsHidden)
		{
			GetWindow().Mode = Window.ModeEnum.Windowed;
		}

		KeepOnScreen();
	}

	private static Rect2I FindNearestScreen(Vector2I point)
	{
		Rect2I nearestScreen = DisplayServer.ScreenGetUsableRect(DisplayServer.GetPrimaryScreen());
		float nearestDistance = float.MaxValue;

		for (int i = 0; i < DisplayServer.GetScreenCount(); i++)
		{
			Rect2I screen = DisplayServer.ScreenGetUsableRect(i);
			Vector2I nearestPointOnScreen = point.Clamp(screen.Position, screen.End);
			float distance = point.DistanceTo(nearestPointOnScreen);

			if (distance < nearestDistance)
			{
				nearestDistance = distance;
				nearestScreen = screen;
			}
		}

		return nearestScreen;
	}

	/// <summary>Brings the window back if its screen disappears, such as an unplugged monitor.</summary>
	private void AddLostWindowCheck()
	{
		var timer = new Timer { WaitTime = LostWindowCheckSeconds, Autostart = true };
		timer.Timeout += () =>
		{
			if (!IsHidden && !IsOnAnyScreen())
			{
				KeepOnScreen();
			}
		};
		AddChild(timer);
	}

	private bool IsOnAnyScreen()
	{
		for (int i = 0; i < DisplayServer.GetScreenCount(); i++)
		{
			if (DisplayServer.ScreenGetUsableRect(i).Intersects(Area))
			{
				return true;
			}
		}

		return false;
	}
}
