using System;
using System.Collections.Generic;
using System.Linq;
using CompanionApp.Common.Drawing;
using CompanionApp.Common.Utilities;
using CompanionApp.Contents.Companions.Profile;
using Godot;

namespace CompanionApp.Contents.Companions.Behavior;

/// <summary>
/// Decides what the companion does and what it says.
/// It is either idle or doing one hobby. Talking, being petted and being dragged are short breaks from that.
/// </summary>
public partial class CompanionBehavior : Node
{
	private readonly RandomPicker _linePicker = new();
	private readonly Timer _finishTimer = new();

	private CompanionProfile _profile = null!;
	private CompanionModes _modes = null!;
	private StringName _speechAnimation = "";
	private int? _hobbyIndex;
	private bool _isDragged;
	private bool _isPetted;

	/// <summary>Raised with the hobby's position in the profile, or null when idle.</summary>
	public event Action<int?>? ActivityChanged;

	[Export]
	public CompanionView View { get; set; } = null!;

	[Export]
	public SpeechBubble SpeechBubble { get; set; } = null!;

	[Export]
	public DesktopWindow DesktopWindow { get; set; } = null!;

	[Export]
	public CompanionSchedule Schedule { get; set; } = null!;

	/// <summary>How long the companion needs to finish when the user is done. The time is random within this range.</summary>
	public FinishDelay FinishDelay { get; set; } = FinishDelay.None;

	private CompanionHobby? CurrentHobby => _hobbyIndex is int index ? _profile.Hobbies[index] : null;

	/// <summary>True between the user saying they are done and the companion being done too.</summary>
	private bool IsFinishing => !_finishTimer.IsStopped();

	public override void _Ready()
	{
		SceneLinks.Require(this, View, nameof(View));
		SceneLinks.Require(this, SpeechBubble, nameof(SpeechBubble));
		SceneLinks.Require(this, DesktopWindow, nameof(DesktopWindow));
		SceneLinks.Require(this, Schedule, nameof(Schedule));

		_finishTimer.OneShot = true;
		_finishTimer.Timeout += OnFinished;
		AddChild(_finishTimer);

		SpeechBubble.Finished += UpdateAnimation;
		Schedule.LongIdleReached += () => Say(_profile.LongIdleLines);
		Schedule.HobbyStartDue += ChooseHobby;
		Schedule.HobbyEndDue += StartIdle;
		Schedule.CommentDue += MakeComment;
	}

	/// <summary>Starts out idle and quiet.</summary>
	public void Begin(CompanionProfile profile, CompanionModes modes)
	{
		_profile = profile;
		_modes = modes;
		_modes.Changed += ApplyChangedModes;

		SwitchTo(null);
	}

	public void StartIdle()
	{
		if (_hobbyIndex != null)
		{
			SwitchTo(null);
			Say(_profile.IdleStartLines);
		}
	}

	/// <param name="index">The hobby's position in the profile.</param>
	public void StartHobby(int index)
	{
		if (_hobbyIndex != index)
		{
			SwitchTo(index);
			Say(_profile.Hobbies[index].StartLines);
		}
	}

	/// <summary>
	/// Starts a random hobby, but only one whose mode allows the companion to choose.
	/// If it is already busy, it chooses something else.
	/// </summary>
	public void ChooseHobby()
	{
		int[] choices = _modes.GetHobbiesToChooseFrom().Where(index => index != _hobbyIndex).ToArray();

		if (choices.Length > 0)
		{
			StartHobby(choices[GD.RandRange(0, choices.Length - 1)]);
		}
	}

	/// <summary>Call this when the user says they are done. The companion finishes too, after a short moment.</summary>
	public void FinishTogether()
	{
		if (_hobbyIndex == null || IsFinishing)
		{
			return;
		}

		if (FinishDelay.IsOn)
		{
			SayWhileBusy(_profile.AlmostDoneLines);
			_finishTimer.Start(FinishDelay.PickSeconds());
		}
		else
		{
			OnFinished();
		}
	}

	public void ReactToClick()
	{
		Schedule.RestartIdleTime();
		Answer(CurrentHobby is { ClickedLines.Length: > 0 } hobby ? hobby.ClickedLines : _profile.ClickedLines);
	}

	public void ReactToPettingStart()
	{
		_isPetted = true;
		View.IsSwaying = true;

		UpdateAnimation();
		Answer(_profile.PettedLines);
	}

	public void ReactToPettingEnd()
	{
		_isPetted = false;
		View.IsSwaying = false;

		UpdateAnimation();
		Schedule.RestartIdleTime();
	}

	public void ReactToPickUp()
	{
		_isDragged = true;

		UpdateAnimation();
		Say(_profile.DraggedLines);
	}

	public void ReactToPutDown()
	{
		_isDragged = false;

		UpdateAnimation();
		Schedule.RestartIdleTime();
	}

	public void StopTalking()
	{
		SpeechBubble.Close();
	}

	private void SwitchTo(int? hobbyIndex)
	{
		_hobbyIndex = hobbyIndex;
		_finishTimer.Stop();

		FollowSchedule();
		StopTalking();
		UpdateAnimation();
		ActivityChanged?.Invoke(hobbyIndex);
	}

	private void FollowSchedule()
	{
		if (_hobbyIndex is int index)
		{
			Schedule.BeginHobby(_modes.GetModeOf(index), _modes.GetPlan(index));
		}
		else
		{
			Schedule.BeginIdle();
		}
	}

	/// <summary>The rules of the current activity may be different now, so its times start again.</summary>
	private void ApplyChangedModes()
	{
		FollowSchedule();
		ActivityChanged?.Invoke(_hobbyIndex);
	}

	private void OnFinished()
	{
		SwitchTo(null);
		Say(_profile.DoneLines);
	}

	private void MakeComment()
	{
		// A comment is never important enough to interrupt something else.
		bool isBusy = SpeechBubble.Visible || _isDragged || _isPetted || IsFinishing;
		string[] lines = CurrentHobby?.Comments.Select(comment => comment.Line).ToArray() ?? [];

		if (!isBusy && _linePicker.Pick(lines) is string line)
		{
			CompanionComment comment = CurrentHobby!.Comments.First(comment => comment.Line == line);
			ShowLine(line, comment.Animation);
		}
	}

	private void Say(IReadOnlyCollection<string> lines)
	{
		if (_linePicker.Pick(lines) is string line)
		{
			ShowLine(line, _profile.TalkAnimation);
		}
	}

	/// <summary>Says something back to the user. This never interrupts a hobby.</summary>
	private void Answer(IReadOnlyCollection<string> lines)
	{
		if (CurrentHobby == null)
		{
			Say(lines);
		}
		else
		{
			SayWhileBusy(lines);
		}
	}

	/// <summary>Says something without stopping what it is doing.</summary>
	private void SayWhileBusy(IReadOnlyCollection<string> lines)
	{
		if (_linePicker.Pick(lines) is string line)
		{
			ShowLine(line, "");
		}
	}

	/// <param name="line">The text to show.</param>
	/// <param name="animation">Played for as long as the text is visible. Empty means no change.</param>
	private void ShowLine(string line, StringName animation)
	{
		if (DesktopWindow.IsHidden)
		{
			return;
		}

		_speechAnimation = animation;
		SpeechBubble.Say(line, DesktopWindow);
		UpdateAnimation();
	}

	private void UpdateAnimation()
	{
		View.Play(ChooseAnimation());
	}

	/// <summary>
	/// Chooses the most important animation of this moment. If the character does not have it,
	/// it keeps the animation of its hobby or of being idle.
	/// Petting does not interrupt a hobby: only the head reacts, and the companion goes on with what it is doing.
	/// </summary>
	private StringName ChooseAnimation()
	{
		StringName current = CurrentHobby?.Animation ?? _profile.IdleAnimation;

		if (_isDragged)
		{
			return ChooseFirst([_profile.DraggedAnimation], current);
		}

		if (_isPetted)
		{
			return CurrentHobby == null ? ChooseFirst([_profile.PettedAnimation, _profile.TalkAnimation], current) : current;
		}

		return SpeechBubble.Visible ? ChooseFirst([_speechAnimation], current) : current;
	}

	/// <summary>Returns the first animation that this character has, or else the fallback.</summary>
	private StringName ChooseFirst(IEnumerable<StringName> animations, StringName fallback)
	{
		return animations.FirstOrDefault(View.Has) ?? fallback;
	}
}
