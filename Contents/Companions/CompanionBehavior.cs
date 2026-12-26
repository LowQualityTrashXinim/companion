using System;
using System.Collections.Generic;
using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Contents.Companions;

/// <summary>
/// Decides what the companion does and when it talks.
/// It is either idle or doing one hobby. Talking, being petted and being dragged are short breaks from that.
/// </summary>
public partial class CompanionBehavior : Node
{
	private const float SecondsPerMinute = 60f;

	private readonly RandomPicker _linePicker = new();

	private CompanionProfile _profile = new();
	private Timer _longIdleTimer = new();
	private int _longIdleMinutes;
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

	/// <summary>How long the companion must be left idle before it speaks up. 0 turns this off.</summary>
	public int LongIdleMinutes
	{
		get => _longIdleMinutes;
		set
		{
			_longIdleMinutes = value;
			RestartLongIdleTimer();
		}
	}

	/// <summary>The hobby the companion is doing, or null when it is idle.</summary>
	private CompanionHobby? CurrentHobby { get; set; }

	public override void _Ready()
	{
		SceneLinks.Require(this, View, nameof(View));
		SceneLinks.Require(this, SpeechBubble, nameof(SpeechBubble));
		SceneLinks.Require(this, DesktopWindow, nameof(DesktopWindow));

		_longIdleTimer.OneShot = true;
		_longIdleTimer.Timeout += OnIdleForLong;
		AddChild(_longIdleTimer);

		SpeechBubble.Finished += OnFinishedTalking;
	}

	/// <summary>Starts out idle and quiet.</summary>
	public void Begin(CompanionProfile profile)
	{
		_profile = profile;
		CurrentHobby = null;

		UpdateAnimation();
		RestartLongIdleTimer();
		ActivityChanged?.Invoke(null);
	}

	public void StartIdle()
	{
		SwitchTo(null, null, _profile.IdleStartLines);
	}

	/// <param name="index">The hobby's position in the profile.</param>
	public void StartHobby(int index)
	{
		CompanionHobby hobby = _profile.Hobbies[index];
		SwitchTo(hobby, index, hobby.StartLines);
	}

	public void ReactToClick()
	{
		Say(CurrentHobby is { ClickedLines.Length: > 0 } hobby ? hobby.ClickedLines : _profile.ClickedLines);
	}

	public void ReactToPettingStart()
	{
		_isPetted = true;
		View.IsSwaying = true;

		UpdateAnimation();
		Say(_profile.PettedLines);
	}

	public void ReactToPettingEnd()
	{
		_isPetted = false;
		View.IsSwaying = false;

		UpdateAnimation();
		RestartLongIdleTimer();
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
		RestartLongIdleTimer();
	}

	public void StopTalking()
	{
		SpeechBubble.Close();
	}

	private void SwitchTo(CompanionHobby? hobby, int? hobbyIndex, IReadOnlyCollection<string> lines)
	{
		if (hobby == CurrentHobby)
		{
			return;
		}

		CurrentHobby = hobby;
		ActivityChanged?.Invoke(hobbyIndex);

		StopTalking();
		UpdateAnimation();
		Say(lines);
	}

	private void Say(IReadOnlyCollection<string> lines)
	{
		RestartLongIdleTimer();

		if (_linePicker.Pick(lines) is string line)
		{
			SpeechBubble.Say(line, DesktopWindow);
			UpdateAnimation();
		}
	}

	/// <summary>
	/// Plays the most important animation of this moment: dragged, then petted, then talking, then the activity.
	/// If there is no petted animation, the talk animation is used for as long as the petting lasts.
	/// </summary>
	private void UpdateAnimation()
	{
		bool isReacting = SpeechBubble.Visible || _isPetted;

		if (_isDragged && !_profile.DraggedAnimation.IsEmpty)
		{
			View.Play(_profile.DraggedAnimation);
		}
		else if (_isPetted && !_profile.PettedAnimation.IsEmpty)
		{
			View.Play(_profile.PettedAnimation);
		}
		else if (isReacting && !_profile.TalkAnimation.IsEmpty)
		{
			View.Play(_profile.TalkAnimation);
		}
		else
		{
			View.Play(CurrentHobby?.Animation ?? _profile.IdleAnimation);
		}
	}

	private void OnFinishedTalking()
	{
		UpdateAnimation();
		RestartLongIdleTimer();
	}

	/// <summary>Starts counting again. Only counts while idle, because a hobby keeps the companion busy.</summary>
	private void RestartLongIdleTimer()
	{
		_longIdleTimer.Stop();

		if (CurrentHobby == null && LongIdleMinutes > 0)
		{
			_longIdleTimer.Start(LongIdleMinutes * SecondsPerMinute);
		}
	}

	private void OnIdleForLong()
	{
		if (DesktopWindow.IsHidden)
		{
			RestartLongIdleTimer();
		}
		else
		{
			Say(_profile.LongIdleLines);
		}
	}
}
