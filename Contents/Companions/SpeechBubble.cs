using System;
using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Contents.Companions;

/// <summary>
/// Shows what the companion says, in a small window of its own next to the companion.
/// It never takes the keyboard away from the app the user is working in.
/// </summary>
public partial class SpeechBubble : Window
{
	private DesktopWindow? _speaker;
	private double _secondsLeft;

	/// <summary>Raised when the bubble disappears.</summary>
	public event Action? Finished;

	[Export]
	public PanelContainer Background { get; set; } = null!;

	[Export]
	public Label Text { get; set; } = null!;

	/// <summary>Longer lines are wrapped.</summary>
	[Export]
	public float WidestLine { get; set; } = 240f;

	/// <summary>Space between the bubble and the companion.</summary>
	[Export]
	public int Gap { get; set; } = 4;

	[Export]
	public float ShortestTime { get; set; } = 2.5f;

	/// <summary>Extra time for longer texts, so there is always enough time to read.</summary>
	[Export]
	public float SecondsPerLetter { get; set; } = 0.06f;

	public override void _Ready()
	{
		SceneLinks.Require(this, Background, nameof(Background));
		SceneLinks.Require(this, Text, nameof(Text));

		WindowInput += CloseWhenClicked;
		SetProcess(false);
	}

	/// <summary>Only runs while the bubble is visible.</summary>
	public override void _Process(double delta)
	{
		_secondsLeft -= delta;

		if (_secondsLeft <= 0.0)
		{
			Close();
		}
		else
		{
			FollowSpeaker();
		}
	}

	/// <summary>Shows a text. If another one is still visible, it is replaced.</summary>
	public void Say(string text, DesktopWindow speaker)
	{
		_speaker = speaker;
		_secondsLeft = ShortestTime + (text.Length * SecondsPerLetter);

		FitToText(text);
		FollowSpeaker();
		Show();
		SetProcess(true);
	}

	public void Close()
	{
		if (Visible)
		{
			SetProcess(false);
			Hide();
			Finished?.Invoke();
		}
	}

	private void FitToText(string text)
	{
		Font font = Text.GetThemeFont("font");
		int fontSize = Text.GetThemeFontSize("font_size");
		Vector2 textSize = font.GetMultilineStringSize(text, HorizontalAlignment.Left, WidestLine, fontSize);

		// The font does not count the extra space that a label puts between lines.
		int lineCount = Mathf.RoundToInt(textSize.Y / font.GetHeight(fontSize));
		textSize.Y += (lineCount - 1) * Text.GetThemeConstant("line_spacing");

		Text.Text = text;
		Text.CustomMinimumSize = textSize.Ceil();

		// The label itself cannot be asked: it still remembers the wrapping of the previous text.
		Vector2 border = Background.GetThemeStylebox("panel").GetMinimumSize();
		Size = (Vector2I)(textSize + border).Ceil() + Vector2I.One;
	}

	/// <summary>Stays above the companion's head, or below its feet if there is no room above.</summary>
	private void FollowSpeaker()
	{
		if (_speaker == null)
		{
			return;
		}

		Rect2I speaker = _speaker.Area;
		Rect2I screen = _speaker.ScreenArea;
		int x = speaker.GetCenter().X - (Size.X / 2);
		int above = speaker.Position.Y - Size.Y - Gap;
		int y = above >= screen.Position.Y ? above : speaker.End.Y + Gap;

		var position = new Vector2I(Mathf.Clamp(x, screen.Position.X, Mathf.Max(screen.Position.X, screen.End.X - Size.X)), y);

		if (Position != position)
		{
			Position = position;
		}
	}

	private void CloseWhenClicked(InputEvent @event)
	{
		if (@event is InputEventMouseButton { Pressed: true })
		{
			Close();
		}
	}
}
