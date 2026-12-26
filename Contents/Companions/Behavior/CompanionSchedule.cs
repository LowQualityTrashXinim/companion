using System;
using CompanionApp.Contents.Companions.Profile;
using Godot;

namespace CompanionApp.Contents.Companions.Behavior;

/// <summary>
/// Keeps track of time for the companion. It only says when something is due.
/// <see cref="CompanionBehavior"/> decides what to do about it.
/// </summary>
public partial class CompanionSchedule : Node
{
	private const double SecondsPerMinute = 60.0;

	private readonly Timer _longIdleTimer = new();
	private readonly Timer _hobbyStartTimer = new();
	private readonly Timer _hobbyEndTimer = new();
	private readonly Timer _commentTimer = new();

	private bool _isIdle;
	private int _longIdleMinutes;
	private int _hobbyStartMinutes;
	private CompanionMode? _mode;

	/// <summary>Raised when the companion was left idle for a long time and may say something.</summary>
	public event Action? LongIdleReached;

	/// <summary>Raised when the companion was idle for long enough to start a hobby by itself.</summary>
	public event Action? HobbyStartDue;

	/// <summary>Raised when a hobby has taken as long as it should.</summary>
	public event Action? HobbyEndDue;

	/// <summary>Raised now and then while the companion is busy.</summary>
	public event Action? CommentDue;

	/// <summary>A hobby starts by itself at least this many minutes after the chosen time.</summary>
	[Export]
	public float ShortestExtraMinutes { get; set; } = 1f;

	/// <summary>A hobby starts by itself at most this many minutes after the chosen time.</summary>
	[Export]
	public float LongestExtraMinutes { get; set; } = 3f;

	/// <summary>How long the companion must be left idle before it speaks up. 0 or less turns this off.</summary>
	public int LongIdleMinutes
	{
		get => _longIdleMinutes;
		set
		{
			_longIdleMinutes = value;
			RestartLongIdle();
		}
	}

	/// <summary>How long the companion must be left idle before it may start a hobby. 0 or less turns this off.</summary>
	public int HobbyStartMinutes
	{
		get => _hobbyStartMinutes;
		set
		{
			_hobbyStartMinutes = value;
			RestartHobbyStart();
		}
	}

	public override void _Ready()
	{
		AddTimer(_longIdleTimer, OnLongIdle);
		AddTimer(_hobbyStartTimer, () => HobbyStartDue?.Invoke());
		AddTimer(_hobbyEndTimer, () => HobbyEndDue?.Invoke());
		AddTimer(_commentTimer, OnCommentDue);
	}

	public void BeginIdle()
	{
		_isIdle = true;
		_mode = null;
		_hobbyEndTimer.Stop();
		_commentTimer.Stop();

		RestartIdleTime();
	}

	public void BeginHobby(CompanionMode mode, HobbyPlan plan)
	{
		_isIdle = false;
		_mode = mode;

		RestartIdleTime();
		RestartComments();

		Start(_hobbyEndTimer, mode.EndsByItself, plan.ShortestMinutes, plan.LongestMinutes);
	}

	/// <summary>Call this when the user did something with the companion, so it does not feel left alone.</summary>
	public void RestartIdleTime()
	{
		RestartLongIdle();
		RestartHobbyStart();
	}

	private void RestartLongIdle()
	{
		Start(_longIdleTimer, _isIdle && LongIdleMinutes > 0, LongIdleMinutes, LongIdleMinutes);
	}

	private void RestartHobbyStart()
	{
		Start(
			_hobbyStartTimer,
			_isIdle && HobbyStartMinutes > 0,
			HobbyStartMinutes + ShortestExtraMinutes,
			HobbyStartMinutes + LongestExtraMinutes);
	}

	private void RestartComments()
	{
		if (_mode != null)
		{
			Start(_commentTimer, _mode.HasComments, _mode.ShortestCommentMinutes, _mode.LongestCommentMinutes);
		}
	}

	private void OnLongIdle()
	{
		// Only this timer starts again. The one that starts a hobby must keep counting.
		RestartLongIdle();
		LongIdleReached?.Invoke();
	}

	private void OnCommentDue()
	{
		RestartComments();
		CommentDue?.Invoke();
	}

	private void AddTimer(Timer timer, Action onTimeout)
	{
		timer.OneShot = true;
		timer.Timeout += onTimeout;
		AddChild(timer);
	}

	/// <summary>Starts a timer with a random time in a range, or stops it if it is not needed.</summary>
	private static void Start(Timer timer, bool isNeeded, double shortestMinutes, double longestMinutes)
	{
		timer.Stop();

		if (isNeeded)
		{
			// The user may have typed the two numbers the wrong way around.
			double shortest = Math.Min(shortestMinutes, longestMinutes);
			double longest = Math.Max(shortestMinutes, longestMinutes);
			double minutes = GD.RandRange(shortest, longest);

			timer.Start(Math.Max(minutes * SecondsPerMinute, 1.0));
		}
	}
}
