using System.Linq;
using CompanionApp.Common.Utilities;
using CompanionApp.Contents.Companions.Behavior;
using CompanionApp.Contents.Companions.Profile;
using Godot;

namespace CompanionApp.Contents.Companions.Menus;

/// <summary>The options tab where the user changes modes and makes new ones.</summary>
public partial class ModeOptions : Control
{
	private CompanionModes _modes = null!;
	private int _selectedIndex;

	[Export]
	public OptionButton ModeChoice { get; set; } = null!;

	[Export]
	public Button DeleteButton { get; set; } = null!;

	[Export]
	public CheckButton EndsByItselfSwitch { get; set; } = null!;

	[Export]
	public CheckButton CanStartByItselfSwitch { get; set; } = null!;

	[Export]
	public SpinBox ShortestCommentInput { get; set; } = null!;

	[Export]
	public SpinBox LongestCommentInput { get; set; } = null!;

	[Export]
	public LineEdit NewNameInput { get; set; } = null!;

	[Export]
	public Button AddButton { get; set; } = null!;

	private CompanionMode SelectedMode => _modes.All[_selectedIndex];

	public override void _Ready()
	{
		SceneLinks.Require(this, ModeChoice, nameof(ModeChoice));
		SceneLinks.Require(this, DeleteButton, nameof(DeleteButton));
		SceneLinks.Require(this, EndsByItselfSwitch, nameof(EndsByItselfSwitch));
		SceneLinks.Require(this, CanStartByItselfSwitch, nameof(CanStartByItselfSwitch));
		SceneLinks.Require(this, ShortestCommentInput, nameof(ShortestCommentInput));
		SceneLinks.Require(this, LongestCommentInput, nameof(LongestCommentInput));
		SceneLinks.Require(this, NewNameInput, nameof(NewNameInput));
		SceneLinks.Require(this, AddButton, nameof(AddButton));
	}

	public void Show(CompanionModes modes)
	{
		_modes = modes;
		_modes.Changed += Refresh;

		ModeChoice.ItemSelected += Select;
		DeleteButton.Pressed += DeleteMode;
		EndsByItselfSwitch.Toggled += _ => SaveMode();
		CanStartByItselfSwitch.Toggled += _ => SaveMode();
		ShortestCommentInput.ValueChanged += _ => SaveMode();
		LongestCommentInput.ValueChanged += _ => SaveMode();
		AddButton.Pressed += AddMode;
		NewNameInput.TextSubmitted += _ => AddMode();
		NewNameInput.TextChanged += _ => UpdateAddButton();

		Refresh();
	}

	private void Select(long index)
	{
		_selectedIndex = (int)index;
		Refresh();
	}

	private void AddMode()
	{
		if (_modes.Add(NewNameInput.Text) != null)
		{
			NewNameInput.Clear();
			Select(_modes.All.Count - 1);
		}
	}

	private void DeleteMode()
	{
		CompanionMode mode = SelectedMode;

		_selectedIndex = 0;
		_modes.Remove(mode);
	}

	private void SaveMode()
	{
		CompanionMode mode = SelectedMode;

		mode.EndsByItself = EndsByItselfSwitch.ButtonPressed;
		mode.CanStartByItself = CanStartByItselfSwitch.ButtonPressed;
		mode.ShortestCommentMinutes = (int)ShortestCommentInput.Value;
		mode.LongestCommentMinutes = (int)LongestCommentInput.Value;

		_modes.SaveModes();
	}

	private void Refresh()
	{
		ModeChoice.Clear();

		foreach (CompanionMode mode in _modes.All)
		{
			ModeChoice.AddItem(mode.Name);
		}

		ModeChoice.Selected = _selectedIndex;
		DeleteButton.Disabled = _modes.IsBuiltIn(SelectedMode);
		EndsByItselfSwitch.SetPressedNoSignal(SelectedMode.EndsByItself);
		CanStartByItselfSwitch.SetPressedNoSignal(SelectedMode.CanStartByItself);
		ShortestCommentInput.SetValueNoSignal(SelectedMode.ShortestCommentMinutes);
		LongestCommentInput.SetValueNoSignal(SelectedMode.LongestCommentMinutes);

		UpdateAddButton();
	}

	/// <summary>A new mode needs a name that is not used yet.</summary>
	private void UpdateAddButton()
	{
		string name = NewNameInput.Text.Trim();
		AddButton.Disabled = name.Length == 0 || _modes.All.Any(mode => mode.Name.ToLowerInvariant() == name.ToLowerInvariant());
	}
}
