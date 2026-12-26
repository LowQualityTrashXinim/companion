using CompanionApp.Common.Utilities;
using CompanionApp.Contents.Companions.Behavior;
using Godot;
using Godot.Collections;

namespace CompanionApp.Contents.Companions.Profile;

/// <summary>
/// What the companion remembers between restarts. Every change is saved right away.
/// A value is null if the user never chose one. The companion profile is used then.
/// </summary>
public sealed class CompanionSettings
{
	private const string Section = "companion";
	private const string PositionKey = "position";
	private const string ScaleKey = "scale";
	private const string FloatsAboveKey = "floats_above_other_windows";
	private const string LongIdleMinutesKey = "long_idle_minutes";
	private const string HobbyStartMinutesKey = "hobby_start_minutes";
	private const string HasFinishDelayKey = "has_finish_delay";
	private const string ShortestFinishSecondsKey = "shortest_finish_seconds";
	private const string LongestFinishSecondsKey = "longest_finish_seconds";
	private const string ModesKey = "modes";
	private const string HobbyPlansKey = "hobby_plans";

	private const float SmallestScale = 0.5f;
	private const float LargestScale = 2f;

	private readonly SettingsFile _file = new("user://companion_settings.cfg");

	/// <summary>Where the window was last left, or null if it was never moved.</summary>
	public Vector2I? Position
	{
		get => GetOptional(PositionKey, Vector2I.Zero);
		set => SaveOptional(PositionKey, value);
	}

	/// <summary>1 is the normal size.</summary>
	public float Scale
	{
		get => Mathf.Clamp(_file.Get(Section, ScaleKey, 1f), SmallestScale, LargestScale);
		set => Save(ScaleKey, value);
	}

	public bool FloatsAboveOtherWindows
	{
		get => _file.Get(Section, FloatsAboveKey, true);
		set => Save(FloatsAboveKey, value);
	}

	/// <summary>How long the companion waits before it speaks up when idle.</summary>
	public int? LongIdleMinutes
	{
		get => GetOptional(LongIdleMinutesKey, 0);
		set => SaveOptional(LongIdleMinutesKey, value);
	}

	/// <summary>How long the companion waits before it starts a hobby by itself.</summary>
	public int? HobbyStartMinutes
	{
		get => GetOptional(HobbyStartMinutesKey, 0);
		set => SaveOptional(HobbyStartMinutesKey, value);
	}

	/// <summary>Whether and how long the companion takes to finish its work after the user.</summary>
	public FinishDelay? FinishDelay
	{
		get => _file.Has(Section, HasFinishDelayKey)
			? new FinishDelay(
				_file.Get(Section, HasFinishDelayKey, true),
				_file.Get(Section, ShortestFinishSecondsKey, 0),
				_file.Get(Section, LongestFinishSecondsKey, 0))
			: null;
		set
		{
			if (value != null)
			{
				_file.Set(Section, HasFinishDelayKey, value.IsOn);
				_file.Set(Section, ShortestFinishSecondsKey, value.ShortestSeconds);
				_file.Set(Section, LongestFinishSecondsKey, value.LongestSeconds);
				_file.Save();
			}
		}
	}

	/// <summary>The rules of every mode, by name. Written and read by <see cref="CompanionModes"/>.</summary>
	public Dictionary Modes
	{
		get => _file.Get(Section, ModesKey, new Dictionary());
		set => Save(ModesKey, value);
	}

	/// <summary>The plan of every hobby, by name. Written and read by <see cref="CompanionModes"/>.</summary>
	public Dictionary HobbyPlans
	{
		get => _file.Get(Section, HobbyPlansKey, new Dictionary());
		set => Save(HobbyPlansKey, value);
	}

	private T? GetOptional<[MustBeVariant] T>(string key, T fallback)
		where T : struct
	{
		return _file.Has(Section, key) ? _file.Get(Section, key, fallback) : null;
	}

	private void SaveOptional<[MustBeVariant] T>(string key, T? value)
		where T : struct
	{
		if (value is T chosenValue)
		{
			Save(key, chosenValue);
		}
	}

	private void Save<[MustBeVariant] T>(string key, T value)
	{
		_file.Set(Section, key, value);
		_file.Save();
	}
}
