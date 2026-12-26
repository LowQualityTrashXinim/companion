using System;
using System.Collections.Generic;
using CompanionApp.Common.Utilities;
using CompanionApp.Contents.Companions.Behavior;
using CompanionApp.Contents.Companions.Profile;
using Godot;

namespace CompanionApp.Contents.Companions.Menus;

/// <summary>
/// The larger pop-up with all options, opened from the small menu.
/// This class looks after the General tab. The other tabs have their own classes.
/// </summary>
public partial class CompanionOptions : Window
{
	private static readonly int[] SizePercentages = [75, 100, 125, 150];

	public event Action<float>? ScaleChanged;

	public event Action<bool>? FloatAboveChanged;

	public event Action<int>? LongIdleMinutesChanged;

	public event Action<int>? HobbyStartMinutesChanged;

	public event Action<FinishDelay>? FinishDelayChanged;

	public event Action? ChooseRequested;

	public event Action? StartingCornerRequested;

	[Export]
	public OptionButton SizeChoice { get; set; } = null!;

	[Export]
	public CheckButton FloatAboveSwitch { get; set; } = null!;

	[Export]
	public SpinBox LongIdleMinutesInput { get; set; } = null!;

	[Export]
	public SpinBox HobbyStartMinutesInput { get; set; } = null!;

	[Export]
	public Button ChooseButton { get; set; } = null!;

	[Export]
	public CheckButton FinishDelaySwitch { get; set; } = null!;

	[Export]
	public SpinBox ShortestFinishInput { get; set; } = null!;

	[Export]
	public SpinBox LongestFinishInput { get; set; } = null!;

	[Export]
	public Button StartingCornerButton { get; set; } = null!;

	[Export]
	public ActivityOptions ActivityTab { get; set; } = null!;

	[Export]
	public ModeOptions ModeTab { get; set; } = null!;

	[Export]
	public Button DoneButton { get; set; } = null!;

	public override void _Ready()
	{
		RequireSceneLinks();

		foreach (int percentage in SizePercentages)
		{
			SizeChoice.AddItem($"{percentage}%");
		}

		SizeChoice.ItemSelected += index => ScaleChanged?.Invoke(SizePercentages[index] / 100f);
		FloatAboveSwitch.Toggled += isOn => FloatAboveChanged?.Invoke(isOn);
		LongIdleMinutesInput.ValueChanged += minutes => LongIdleMinutesChanged?.Invoke((int)minutes);
		HobbyStartMinutesInput.ValueChanged += minutes => HobbyStartMinutesChanged?.Invoke((int)minutes);
		ChooseButton.Pressed += () => ChooseRequested?.Invoke();
		FinishDelaySwitch.Toggled += _ => ChangeFinishDelay();
		ShortestFinishInput.ValueChanged += _ => ChangeFinishDelay();
		LongestFinishInput.ValueChanged += _ => ChangeFinishDelay();
		StartingCornerButton.Pressed += () => StartingCornerRequested?.Invoke();
		DoneButton.Pressed += Hide;
		CloseRequested += Hide;
	}

	public void Open()
	{
		PopupCentered();
		GrabFocus();
	}

	/// <summary>Fills the tabs for activities and modes. They stay up to date by themselves.</summary>
	public void ShowActivities(IReadOnlyList<CompanionHobby> hobbies, CompanionModes modes)
	{
		ActivityTab.Show(hobbies, modes);
		ModeTab.Show(modes);
	}

	/// <summary>Updates the size choice without raising <see cref="ScaleChanged"/>.</summary>
	public void ShowScale(float scale)
	{
		SizeChoice.Selected = Array.IndexOf(SizePercentages, Mathf.RoundToInt(scale * 100f));
	}

	/// <summary>Updates the switch without raising <see cref="FloatAboveChanged"/>.</summary>
	public void ShowFloatAbove(bool isOn)
	{
		FloatAboveSwitch.SetPressedNoSignal(isOn);
	}

	/// <summary>Updates the minutes without raising <see cref="LongIdleMinutesChanged"/>.</summary>
	public void ShowLongIdleMinutes(int minutes)
	{
		LongIdleMinutesInput.SetValueNoSignal(minutes);
	}

	/// <summary>Updates the minutes without raising <see cref="HobbyStartMinutesChanged"/>.</summary>
	public void ShowHobbyStartMinutes(int minutes)
	{
		HobbyStartMinutesInput.SetValueNoSignal(minutes);
	}

	/// <summary>Updates the delay without raising <see cref="FinishDelayChanged"/>.</summary>
	public void ShowFinishDelay(FinishDelay delay)
	{
		FinishDelaySwitch.SetPressedNoSignal(delay.IsOn);
		ShortestFinishInput.SetValueNoSignal(delay.ShortestSeconds);
		LongestFinishInput.SetValueNoSignal(delay.LongestSeconds);
		ShortestFinishInput.Editable = delay.IsOn;
		LongestFinishInput.Editable = delay.IsOn;
	}

	private void ChangeFinishDelay()
	{
		FinishDelayChanged?.Invoke(new FinishDelay(
			FinishDelaySwitch.ButtonPressed,
			(int)ShortestFinishInput.Value,
			(int)LongestFinishInput.Value));
	}

	private void RequireSceneLinks()
	{
		SceneLinks.Require(this, SizeChoice, nameof(SizeChoice));
		SceneLinks.Require(this, FloatAboveSwitch, nameof(FloatAboveSwitch));
		SceneLinks.Require(this, LongIdleMinutesInput, nameof(LongIdleMinutesInput));
		SceneLinks.Require(this, HobbyStartMinutesInput, nameof(HobbyStartMinutesInput));
		SceneLinks.Require(this, ChooseButton, nameof(ChooseButton));
		SceneLinks.Require(this, FinishDelaySwitch, nameof(FinishDelaySwitch));
		SceneLinks.Require(this, ShortestFinishInput, nameof(ShortestFinishInput));
		SceneLinks.Require(this, LongestFinishInput, nameof(LongestFinishInput));
		SceneLinks.Require(this, StartingCornerButton, nameof(StartingCornerButton));
		SceneLinks.Require(this, ActivityTab, nameof(ActivityTab));
		SceneLinks.Require(this, ModeTab, nameof(ModeTab));
		SceneLinks.Require(this, DoneButton, nameof(DoneButton));
	}
}
