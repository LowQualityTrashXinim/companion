using System;
using Godot;

namespace CompanionApp.Common.Utilities;

/// <summary>
/// Lets the user move the app's window by holding the left mouse button on it.
/// Pressing without moving counts as a click instead.
/// </summary>
public partial class WindowDragger : Node
{
	private Vector2I _pressedAt;
	private Vector2I _grabOffset;
	private bool _isDragging;
	private int _normalMaxFps;

	/// <summary>Raised when the user presses and lets go without moving the window.</summary>
	public event Action? Clicked;

	/// <summary>Raised once when the window starts to move.</summary>
	public event Action? DragStarted;

	/// <summary>Raised once when the user lets go of the window after moving it.</summary>
	public event Action? DragEnded;

	/// <summary>Dragging needs a higher frame rate than resting to look smooth.</summary>
	[Export]
	public int DraggingFps { get; set; } = 60;

	/// <summary>How far the mouse must move, in pixels, before a press becomes a drag.</summary>
	[Export]
	public float DragStartDistance { get; set; } = 6f;

	public override void _Ready()
	{
		// Only runs every frame while the left button is held.
		SetProcess(false);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } && !IsProcessing())
		{
			_pressedAt = DisplayServer.MouseGetPosition();
			_grabOffset = _pressedAt - GetWindow().Position;
			SetProcess(true);
		}
	}

	public override void _Process(double delta)
	{
		Vector2I mouse = DisplayServer.MouseGetPosition();

		if (!DisplayServer.MouseGetButtonState().HasFlag(MouseButtonMask.Left))
		{
			Release();
		}
		else if (_isDragging)
		{
			GetWindow().Position = mouse - _grabOffset;
		}
		else if (_pressedAt.DistanceTo(mouse) >= DragStartDistance)
		{
			StartDrag();
		}
	}

	private void StartDrag()
	{
		_isDragging = true;
		_normalMaxFps = Engine.MaxFps;
		Engine.MaxFps = DraggingFps;
		DragStarted?.Invoke();
	}

	private void Release()
	{
		SetProcess(false);

		if (!_isDragging)
		{
			Clicked?.Invoke();
			return;
		}

		_isDragging = false;
		Engine.MaxFps = _normalMaxFps;
		DragEnded?.Invoke();
	}
}
