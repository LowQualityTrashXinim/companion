using System;
using System.Collections.Generic;
using System.Linq;
using CompanionApp.Contents.Companions.Behavior;
using CompanionApp.Contents.Companions.Profile;
using Godot;

namespace CompanionApp.Contents.Companions.Menus;

/// <summary>The small menu that opens when the companion is right-clicked.</summary>
public partial class CompanionMenu : PopupMenu
{
	private const int IdleId = 0;
	private const int ChooseId = 1;
	private const int FirstHobbyId = 10;

	private readonly PopupMenu _activities = new();
	private readonly HashSet<int> _endlessHobbies = [];

	private int? _hobbyIndex;

	private enum Item
	{
		Finish,
		Activity,
		FloatAbove,
		Hide,
		MoreOptions,
		Close,
	}

	public event Action? IdleRequested;

	/// <summary>Raised with the position of the chosen hobby in the list given to <see cref="ShowHobbies"/>.</summary>
	public event Action<int>? HobbyRequested;

	/// <summary>Raised when the companion should choose a hobby itself.</summary>
	public event Action? ChooseRequested;

	/// <summary>Raised when the user is done with their work.</summary>
	public event Action? FinishRequested;

	public event Action<bool>? FloatAboveChanged;

	public event Action? HideRequested;

	public event Action? MoreOptionsRequested;

	public event Action? QuitRequested;

	public override void _Ready()
	{
		AddItem("I am done with my work", (int)Item.Finish);
		AddSubmenuNodeItem("Activity", _activities, (int)Item.Activity);
		AddSeparator();
		AddCheckItem("Float above other windows", (int)Item.FloatAbove);
		AddItem("Hide", (int)Item.Hide);
		AddItem("More options...", (int)Item.MoreOptions);
		AddSeparator();
		AddItem("Close", (int)Item.Close);

		IdPressed += OnItemPressed;
		_activities.IdPressed += OnActivityPressed;
	}

	/// <summary>Fills the activity list, with the hobbies grouped by mode.</summary>
	public void ShowHobbies(IReadOnlyList<CompanionHobby> hobbies, CompanionModes modes)
	{
		_activities.Clear();
		_endlessHobbies.Clear();

		_activities.AddRadioCheckItem("Idle", IdleId);
		_activities.AddItem("Let it choose", ChooseId);

		foreach (CompanionMode mode in modes.All)
		{
			int[] members = Enumerable.Range(0, hobbies.Count).Where(index => modes.GetModeOf(index) == mode).ToArray();

			if (members.Length == 0)
			{
				continue;
			}

			_activities.AddSeparator(mode.Name);

			foreach (int index in members)
			{
				_activities.AddRadioCheckItem(hobbies[index].Name, FirstHobbyId + index);

				if (!mode.EndsByItself)
				{
					_endlessHobbies.Add(index);
				}
			}
		}

		_activities.SetItemDisabled(_activities.GetItemIndex(ChooseId), modes.GetHobbiesToChooseFrom().Length == 0);
		ShowCurrentActivity(_hobbyIndex);
	}

	/// <summary>Marks what the companion is doing now.</summary>
	/// <param name="hobbyIndex">Position of the hobby, or null when idle.</param>
	public void ShowCurrentActivity(int? hobbyIndex)
	{
		_hobbyIndex = hobbyIndex;
		int currentId = hobbyIndex is int index ? FirstHobbyId + index : IdleId;

		for (int i = 0; i < _activities.ItemCount; i++)
		{
			_activities.SetItemChecked(i, _activities.GetItemId(i) == currentId && !_activities.IsItemSeparator(i));
		}

		// Only work without a time limit needs to be told when it is over.
		bool canFinish = hobbyIndex is int hobby && _endlessHobbies.Contains(hobby);
		SetItemDisabled(GetItemIndex((int)Item.Finish), !canFinish);
	}

	/// <summary>Opens the menu at the mouse, moved if needed to fit on the screen.</summary>
	public void OpenAtMouse()
	{
		Vector2I mouse = DisplayServer.MouseGetPosition();
		Rect2I screen = DisplayServer.ScreenGetUsableRect(DisplayServer.GetScreenFromRect(new Rect2(mouse, Vector2.One)));
		Vector2I menuSize = (Vector2I)GetContentsMinimumSize().Ceil();
		Vector2I highestPosition = (screen.End - menuSize).Max(screen.Position);

		Popup(new Rect2I(mouse.Clamp(screen.Position, highestPosition), menuSize));
	}

	/// <summary>Updates the check mark without raising <see cref="FloatAboveChanged"/>.</summary>
	public void ShowFloatAbove(bool isOn)
	{
		SetItemChecked(GetItemIndex((int)Item.FloatAbove), isOn);
	}

	private void OnActivityPressed(long id)
	{
		switch (id)
		{
			case IdleId:
				IdleRequested?.Invoke();
				break;
			case ChooseId:
				ChooseRequested?.Invoke();
				break;
			default:
				HobbyRequested?.Invoke((int)id - FirstHobbyId);
				break;
		}
	}

	private void OnItemPressed(long id)
	{
		switch ((Item)id)
		{
			case Item.Finish:
				FinishRequested?.Invoke();
				break;
			case Item.FloatAbove:
				FloatAboveChanged?.Invoke(!IsItemChecked(GetItemIndex((int)id)));
				break;
			case Item.Hide:
				HideRequested?.Invoke();
				break;
			case Item.MoreOptions:
				MoreOptionsRequested?.Invoke();
				break;
			case Item.Close:
				QuitRequested?.Invoke();
				break;
		}
	}
}
