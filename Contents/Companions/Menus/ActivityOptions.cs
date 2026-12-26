using System.Collections.Generic;
using CompanionApp.Common.Utilities;
using CompanionApp.Contents.Companions.Behavior;
using CompanionApp.Contents.Companions.Profile;
using Godot;

namespace CompanionApp.Contents.Companions.Menus;

/// <summary>The options tab where the user chooses the mode and the duration of every hobby.</summary>
public partial class ActivityOptions : Control
{
	private const int LongestPossibleMinutes = 600;

	private readonly List<Row> _rows = [];

	private CompanionModes _modes = null!;

	/// <summary>Holds one row per hobby, with these columns: name, mode, shortest and longest time.</summary>
	[Export]
	public GridContainer Table { get; set; } = null!;

	public override void _Ready()
	{
		SceneLinks.Require(this, Table, nameof(Table));
	}

	public void Show(IReadOnlyList<CompanionHobby> hobbies, CompanionModes modes)
	{
		_modes = modes;

		for (int i = 0; i < hobbies.Count; i++)
		{
			_rows.Add(CreateRow(i, hobbies[i].Name));
		}

		_modes.Changed += Refresh;
		Refresh();
	}

	private Row CreateRow(int hobbyIndex, string name)
	{
		var label = new Label { Text = name, SizeFlagsHorizontal = SizeFlags.ExpandFill };
		var modeChoice = new OptionButton { CustomMinimumSize = new Vector2(120f, 0f) };
		var shortest = CreateMinutesInput();
		var longest = CreateMinutesInput();

		modeChoice.ItemSelected += choice => SavePlan(hobbyIndex, _modes.All[(int)choice].Name);
		shortest.ValueChanged += _ => SavePlan(hobbyIndex, _modes.GetPlan(hobbyIndex).ModeName);
		longest.ValueChanged += _ => SavePlan(hobbyIndex, _modes.GetPlan(hobbyIndex).ModeName);

		Table.AddChild(label);
		Table.AddChild(modeChoice);
		Table.AddChild(shortest);
		Table.AddChild(longest);

		return new Row(modeChoice, shortest, longest);
	}

	private void SavePlan(int hobbyIndex, string modeName)
	{
		Row row = _rows[hobbyIndex];
		_modes.SetPlan(hobbyIndex, new HobbyPlan(modeName, (int)row.Shortest.Value, (int)row.Longest.Value));
	}

	private void Refresh()
	{
		for (int i = 0; i < _rows.Count; i++)
		{
			Row row = _rows[i];
			CompanionMode currentMode = _modes.GetModeOf(i);
			HobbyPlan plan = _modes.GetPlan(i);

			row.ModeChoice.Clear();

			foreach (CompanionMode mode in _modes.All)
			{
				row.ModeChoice.AddItem(mode.Name);

				if (mode == currentMode)
				{
					row.ModeChoice.Selected = row.ModeChoice.ItemCount - 1;
				}
			}

			row.Shortest.SetValueNoSignal(plan.ShortestMinutes);
			row.Longest.SetValueNoSignal(plan.LongestMinutes);

			// The duration has no meaning if the hobby only ends when the user is done.
			row.Shortest.Editable = currentMode.EndsByItself;
			row.Longest.Editable = currentMode.EndsByItself;
		}
	}

	private static SpinBox CreateMinutesInput()
	{
		return new SpinBox { MinValue = 1, MaxValue = LongestPossibleMinutes, Rounded = true, Suffix = "min" };
	}

	private sealed record Row(OptionButton ModeChoice, SpinBox Shortest, SpinBox Longest);
}
