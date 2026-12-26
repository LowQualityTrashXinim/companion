using System;
using CompanionApp.Common.Drawing;
using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Contents.Companions.Behavior;

/// <summary>
/// Notices when the user holds the left mouse button on the companion's head.
/// The rest of the body is left to <see cref="WindowDragger"/>, which picks the companion up.
/// </summary>
public partial class PettingDetector : Node
{
	private Vector2I _pressedAt;
	private double _secondsHeld;
	private bool _isPetting;

	/// <summary>Raised when the head was only clicked, not held.</summary>
	public event Action? HeadClicked;

	/// <summary>Raised once when the user begins to pet the companion.</summary>
	public event Action? PettingStarted;

	/// <summary>Raised once when the user lets go.</summary>
	public event Action? PettingEnded;

	[Export]
	public CompanionView View { get; set; } = null!;

	/// <summary>How long the button must be held before a click becomes petting.</summary>
	[Export]
	public float HoldSeconds { get; set; } = 0.25f;

	/// <summary>Moving this far while holding also starts the petting, in screen pixels.</summary>
	[Export]
	public float StartDistance { get; set; } = 6f;

	public override void _Ready()
	{
		SceneLinks.Require(this, View, nameof(View));

		// Only runs every frame while the left button is held.
		SetProcess(false);
	}

	/// <remarks>
	/// This uses _Input because it always runs before _UnhandledInput, where the window dragger listens.
	/// A press on the head is marked as handled, so it never picks the companion up as well.
	/// </remarks>
	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseMotion { ButtonMask: 0 } motion)
		{
			ShowWhatHoldingDoes(View.IsOnHead(motion.Position));
		}
		else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press
			&& View.IsOnHead(press.Position))
		{
			StartHolding();
			GetViewport().SetInputAsHandled();
		}
	}

	public override void _Process(double delta)
	{
		if (!DisplayServer.MouseGetButtonState().HasFlag(MouseButtonMask.Left))
		{
			Release();
			return;
		}

		_secondsHeld += delta;

		bool hasMoved = _pressedAt.DistanceTo(DisplayServer.MouseGetPosition()) >= StartDistance;

		if (!_isPetting && (_secondsHeld >= HoldSeconds || hasMoved))
		{
			_isPetting = true;
			PettingStarted?.Invoke();
		}
	}

	private void StartHolding()
	{
		_pressedAt = DisplayServer.MouseGetPosition();
		_secondsHeld = 0.0;
		SetProcess(true);
	}

	private void Release()
	{
		SetProcess(false);

		if (_isPetting)
		{
			_isPetting = false;
			PettingEnded?.Invoke();
		}
		else
		{
			HeadClicked?.Invoke();
		}
	}

	/// <summary>Changes the mouse cursor: a pointing hand on the head, a move cursor on the body.</summary>
	private static void ShowWhatHoldingDoes(bool isOnHead)
	{
		Input.SetDefaultCursorShape(isOnHead ? Input.CursorShape.PointingHand : Input.CursorShape.Move);
	}
}
