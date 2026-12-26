using System;
using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Contents.Companions;

/// <summary>The larger pop-up with all options, opened from the small menu.</summary>
public partial class CompanionOptions : Window
{
	private static readonly int[] SizePercentages = [75, 100, 125, 150];

	public event Action<float>? ScaleChanged;

	public event Action<bool>? FloatAboveChanged;

	public event Action<int>? LongIdleMinutesChanged;

	public event Action? StartingCornerRequested;

	[Export]
	public OptionButton SizeChoice { get; set; } = null!;

	[Export]
	public CheckButton FloatAboveSwitch { get; set; } = null!;

	[Export]
	public SpinBox LongIdleMinutesInput { get; set; } = null!;

	[Export]
	public Button StartingCornerButton { get; set; } = null!;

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
		StartingCornerButton.Pressed += () => StartingCornerRequested?.Invoke();
		DoneButton.Pressed += Hide;
		CloseRequested += Hide;
	}

	public void Open()
	{
		PopupCentered();
		GrabFocus();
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

	private void RequireSceneLinks()
	{
		SceneLinks.Require(this, SizeChoice, nameof(SizeChoice));
		SceneLinks.Require(this, FloatAboveSwitch, nameof(FloatAboveSwitch));
		SceneLinks.Require(this, LongIdleMinutesInput, nameof(LongIdleMinutesInput));
		SceneLinks.Require(this, StartingCornerButton, nameof(StartingCornerButton));
		SceneLinks.Require(this, DoneButton, nameof(DoneButton));
	}
}
