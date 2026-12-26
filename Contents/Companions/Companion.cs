using System.Linq;
using CompanionApp.Common.Drawing;
using CompanionApp.Common.Utilities;
using CompanionApp.Contents.Companions.Behavior;
using CompanionApp.Contents.Companions.Menus;
using CompanionApp.Contents.Companions.Profile;
using Godot;

namespace CompanionApp.Contents.Companions;

/// <summary>
/// The starting point of the app. Connects the companion, the desktop window,
/// the menus and the saved settings. The actual work happens in those classes.
/// </summary>
public partial class Companion : Node2D
{
	private readonly CompanionSettings _settings = new();

	private CompanionModes _modes = null!;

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
	public CompanionSchedule Schedule { get; set; } = null!;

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

		_modes = new CompanionModes(Profile, _settings);

		ShowProfile();
		RestoreWindow();
		ConnectControls();

		RestoreBehavior();

		Behavior.Begin(Profile, _modes);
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
		SceneLinks.Require(this, Schedule, nameof(Schedule));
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
		View.SetArt(Profile.Art);
		TellMissingAnimations();

		DesktopWindow.SetNormalSize(Profile.GetSizeOnScreen());
		Menu.ShowHobbies(Profile.Hobbies, _modes);
		Options.ShowActivities(Profile.Hobbies, _modes);
	}

	/// <summary>Helps to find typing mistakes. A missing animation is allowed, so the app goes on.</summary>
	private void TellMissingAnimations()
	{
		StringName[] missing = Profile.GetOptionalAnimations().Where(animation => !View.Has(animation)).ToArray();

		if (missing.Length > 0)
		{
			GD.Print($"This character has no animation for: {string.Join(", ", missing.AsEnumerable())}. It keeps its current one instead.");
		}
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

	/// <summary>Uses what the user chose before, or else what the developer chose in the profile.</summary>
	private void RestoreBehavior()
	{
		SetLongIdleMinutes(_settings.LongIdleMinutes ?? Profile.LongIdleMinutes);
		SetHobbyStartMinutes(_settings.HobbyStartMinutes ?? Profile.HobbyStartMinutes);
		SetFinishDelay(_settings.FinishDelay
			?? new FinishDelay(Profile.HasFinishDelay, Profile.ShortestFinishSeconds, Profile.LongestFinishSeconds));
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

		_modes.Changed += () => Menu.ShowHobbies(Profile.Hobbies, _modes);
		Behavior.ActivityChanged += Menu.ShowCurrentActivity;
		Menu.IdleRequested += Behavior.StartIdle;
		Menu.HobbyRequested += Behavior.StartHobby;
		Menu.ChooseRequested += Behavior.ChooseHobby;
		Menu.FinishRequested += Behavior.FinishTogether;

		Menu.FloatAboveChanged += ChangeFloatAbove;
		Menu.HideRequested += HideCompanion;
		Menu.MoreOptionsRequested += Options.Open;
		Menu.QuitRequested += () => GetTree().Quit();

		Options.ScaleChanged += ChangeScale;
		Options.FloatAboveChanged += ChangeFloatAbove;
		Options.LongIdleMinutesChanged += ChangeLongIdleMinutes;
		Options.HobbyStartMinutesChanged += ChangeHobbyStartMinutes;
		Options.FinishDelayChanged += ChangeFinishDelay;
		Options.ChooseRequested += Behavior.ChooseHobby;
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

	private void ChangeHobbyStartMinutes(int minutes)
	{
		SetHobbyStartMinutes(minutes);
		_settings.HobbyStartMinutes = minutes;
	}

	private void ChangeFinishDelay(FinishDelay delay)
	{
		SetFinishDelay(delay);
		_settings.FinishDelay = delay;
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
		Schedule.LongIdleMinutes = minutes;
		Options.ShowLongIdleMinutes(minutes);
	}

	private void SetHobbyStartMinutes(int minutes)
	{
		Schedule.HobbyStartMinutes = minutes;
		Options.ShowHobbyStartMinutes(minutes);
	}

	private void SetFinishDelay(FinishDelay delay)
	{
		Behavior.FinishDelay = delay;
		Options.ShowFinishDelay(delay);
	}

	private void SetFloatAbove(bool isOn)
	{
		DesktopWindow.FloatsAboveOtherWindows = isOn;
		Menu.ShowFloatAbove(isOn);
		Options.ShowFloatAbove(isOn);
	}
}
