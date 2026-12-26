using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Contents.Companions;

/// <summary>What the companion remembers between restarts. Every change is saved right away.</summary>
public sealed class CompanionSettings
{
	private const string Section = "companion";
	private const string PositionKey = "position";
	private const string ScaleKey = "scale";
	private const string FloatsAboveKey = "floats_above_other_windows";
	private const string LongIdleMinutesKey = "long_idle_minutes";

	private const float SmallestScale = 0.5f;
	private const float LargestScale = 2f;

	private readonly SettingsFile _file = new("user://companion_settings.cfg");

	/// <summary>Where the window was last left, or null if it was never moved.</summary>
	public Vector2I? Position
	{
		get => _file.Has(Section, PositionKey) ? _file.Get(Section, PositionKey, Vector2I.Zero) : null;
		set
		{
			if (value is Vector2I position)
			{
				Save(PositionKey, position);
			}
		}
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

	/// <summary>How long the companion waits before it speaks up when idle, or null if the user never chose.</summary>
	public int? LongIdleMinutes
	{
		get => _file.Has(Section, LongIdleMinutesKey) ? Mathf.Max(_file.Get(Section, LongIdleMinutesKey, 0), 0) : null;
		set
		{
			if (value is int minutes)
			{
				Save(LongIdleMinutesKey, minutes);
			}
		}
	}

	private void Save<[MustBeVariant] T>(string key, T value)
	{
		_file.Set(Section, key, value);
		_file.Save();
	}
}
