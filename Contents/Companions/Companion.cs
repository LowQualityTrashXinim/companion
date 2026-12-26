using System.Linq;
using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Contents.Companions;

/// <summary>
/// The starting point of the app. Connects the companion, the desktop window,
/// the menus and the saved settings. The actual work happens in those classes.
/// </summary>
public partial class Companion : Node2D
{
	private readonly CompanionSettings _settings = new();

	[Export]
	public DesktopWindow DesktopWindow { get; set; } = null!;

	[Export]
	public WindowDragger WindowDragger { get; set; } = null!;

	/// <summary>The art, hobbies and lines of this companion.</summary>
	[Export]
	public CompanionProfile Profile { get; set; } = null!;

	[Export]
	public CompanionView View { get; set; } = null!;

	[Export]
	public CompanionBehavior Behavior { get; set; } = null!;

	[Export]
	public PettingDetector PettingDetector { get; set; } = null!;

	[Export]
	public CompanionMenu Menu { get; set; } = null!;

	[Export]
	public CompanionOptions Options { get; set; } = null!;

	[Export]
	public StatusIndicator TrayIcon { get; set; } = null!;

	public override void _Ready()
	{
		RequireSceneLinks();

		RequireValidProfile();

		ShowProfile();
		RestoreWindow();
		ConnectControls();

		SetLongIdleMinutes(_settings.LongIdleMinutes ?? Profile.LongIdleMinutes);
		Behavior.Begin(Profile);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false })
		{
			Menu.OpenAtMouse();
		}
	}

	private void RequireSceneLinks()
	{
		SceneLinks.Require(this, DesktopWindow, nameof(DesktopWindow));
		SceneLinks.Require(this, WindowDragger, nameof(WindowDragger));
		SceneLinks.Require(this, Profile, nameof(Profile));
		SceneLinks.Require(this, View, nameof(View));
		SceneLinks.Require(this, Behavior, nameof(Behavior));
		SceneLinks.Require(this, PettingDetector, nameof(PettingDetector));
		SceneLinks.Require(this, Menu, nameof(Menu));
		SceneLinks.Require(this, Options, nameof(Options));
		SceneLinks.Require(this, TrayIcon, nameof(TrayIcon));
	}

	private void RequireValidProfile()
	{
		if (Profile.FindProblem() is string problem)
		{
			SceneLinks.StopApp(this, problem);
		}
	}

	private void ShowProfile()
	{
		View.SetArt(Profile);
		DesktopWindow.SetNormalSize(Profile.GetSizeOnScreen());
		Menu.ShowHobbies(Profile.Hobbies.Select(hobby => hobby.Name));
	}

	private void RestoreWindow()
	{
		SetScale(_settings.Scale);
		SetFloatAbove(_settings.FloatsAboveOtherWindows);

		if (_settings.Position is Vector2I position)
		{
			DesktopWindow.MoveTo(position);
			DesktopWindow.KeepOnScreen();
		}
		else
		{
			DesktopWindow.MoveToStartingCorner();
		}
	}

	private void ConnectControls()
	{
		// Only the companion itself reacts to the mouse. The empty space around it does not.
		View.OutlineChanged += DesktopWindow.SetClickArea;

		WindowDragger.Clicked += Behavior.ReactToClick;
		WindowDragger.DragStarted += Behavior.ReactToPickUp;
		WindowDragger.DragEnded += Behavior.ReactToPutDown;
		WindowDragger.DragEnded += KeepOnScreenAndRemember;
		PettingDetector.HeadClicked += Behavior.ReactToClick;
		PettingDetector.PettingStarted += Behavior.ReactToPettingStart;
		PettingDetector.PettingEnded += Behavior.ReactToPettingEnd;

		Behavior.ActivityChanged += Menu.ShowCurrentActivity;
		Menu.IdleRequested += Behavior.StartIdle;
		Menu.HobbyRequested += Behavior.StartHobby;

		Menu.FloatAboveChanged += ChangeFloatAbove;
		Menu.HideRequested += HideCompanion;
		Menu.MoreOptionsRequested += Options.Open;
		Menu.QuitRequested += () => GetTree().Quit();

		Options.ScaleChanged += ChangeScale;
		Options.FloatAboveChanged += ChangeFloatAbove;
		Options.LongIdleMinutesChanged += ChangeLongIdleMinutes;
		Options.StartingCornerRequested += ReturnToStartingCorner;

		TrayIcon.Pressed += (_, _) => DesktopWindow.ShowWindow();
	}

	private void HideCompanion()
	{
		Behavior.StopTalking();
		DesktopWindow.HideWindow();
	}

	private void ChangeScale(float scale)
	{
		SetScale(scale);
		_settings.Scale = scale;
		KeepOnScreenAndRemember();
	}

	private void ChangeFloatAbove(bool isOn)
	{
		SetFloatAbove(isOn);
		_settings.FloatsAboveOtherWindows = isOn;
	}

	private void ChangeLongIdleMinutes(int minutes)
	{
		SetLongIdleMinutes(minutes);
		_settings.LongIdleMinutes = minutes;
	}

	private void ReturnToStartingCorner()
	{
		DesktopWindow.MoveToStartingCorner();
		_settings.Position = DesktopWindow.Position;
	}

	private void KeepOnScreenAndRemember()
	{
		DesktopWindow.KeepOnScreen();
		_settings.Position = DesktopWindow.Position;
	}

	private void SetScale(float scale)
	{
		DesktopWindow.SetScale(scale);
		Options.ShowScale(scale);
	}

	private void SetLongIdleMinutes(int minutes)
	{
		Behavior.LongIdleMinutes = minutes;
		Options.ShowLongIdleMinutes(minutes);
	}

	private void SetFloatAbove(bool isOn)
	{
		DesktopWindow.FloatsAboveOtherWindows = isOn;
		Menu.ShowFloatAbove(isOn);
		Options.ShowFloatAbove(isOn);
	}
}
