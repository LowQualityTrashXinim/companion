using System;
using System.Collections.Generic;
using Godot;

namespace CompanionApp.Contents.Companions;

/// <summary>The small menu that opens when the companion is right-clicked.</summary>
public partial class CompanionMenu : PopupMenu
{
	private enum Item
	{
		Activity,
		FloatAbove,
		Hide,
		MoreOptions,
		Close,
	}

	private const int IdleIndex = 0;

	private readonly PopupMenu _activities = new();

	public event Action? IdleRequested;

	/// <summary>Raised with the position of the chosen hobby in the list given to <see cref="ShowHobbies"/>.</summary>
	public event Action<int>? HobbyRequested;

	public event Action<bool>? FloatAboveChanged;

	public event Action? HideRequested;

	public event Action? MoreOptionsRequested;

	public event Action? QuitRequested;

	public override void _Ready()
	{
		AddSubmenuNodeItem("Activity", _activities, (int)Item.Activity);
		AddSeparator();
		AddCheckItem("Float above other windows", (int)Item.FloatAbove);
		AddItem("Hide", (int)Item.Hide);
		AddItem("More options...", (int)Item.MoreOptions);
		AddSeparator();
		AddItem("Close", (int)Item.Close);

		IdPressed += OnItemPressed;
		_activities.IndexPressed += OnActivityPressed;
	}

	/// <summary>Fills the activity list: idle first, then every hobby.</summary>
	public void ShowHobbies(IEnumerable<string> hobbyNames)
	{
		_activities.Clear();
		_activities.AddRadioCheckItem("Idle");

		foreach (string name in hobbyNames)
		{
			_activities.AddRadioCheckItem(name);
		}
	}

	/// <summary>Marks what the companion is doing now.</summary>
	/// <param name="hobbyIndex">Position of the hobby, or null when idle.</param>
	public void ShowCurrentActivity(int? hobbyIndex)
	{
		int currentIndex = hobbyIndex is int index ? index + IdleIndex + 1 : IdleIndex;

		for (int i = 0; i < _activities.ItemCount; i++)
		{
			_activities.SetItemChecked(i, i == currentIndex);
		}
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

	private void OnActivityPressed(long index)
	{
		if (index == IdleIndex)
		{
			IdleRequested?.Invoke();
		}
		else
		{
			HobbyRequested?.Invoke((int)index - IdleIndex - 1);
		}
	}

	private void OnItemPressed(long id)
	{
		switch ((Item)id)
		{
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
