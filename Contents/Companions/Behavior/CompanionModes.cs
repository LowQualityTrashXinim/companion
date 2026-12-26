using System;
using System.Collections.Generic;
using System.Linq;
using CompanionApp.Contents.Companions.Profile;
using Godot;
using Godot.Collections;

namespace CompanionApp.Contents.Companions.Behavior;

/// <summary>
/// Knows every mode and which hobby belongs to which one.
/// It starts from the profile and adds what the user changed. Every change is saved right away.
/// </summary>
public sealed class CompanionModes
{
	private const string EndsByItselfKey = "ends_by_itself";
	private const string CanStartByItselfKey = "can_start_by_itself";
	private const string ShortestCommentKey = "shortest_comment_minutes";
	private const string LongestCommentKey = "longest_comment_minutes";
	private const string ModeKey = "mode";
	private const string ShortestMinutesKey = "shortest_minutes";
	private const string LongestMinutesKey = "longest_minutes";

	private readonly CompanionProfile _profile;
	private readonly CompanionSettings _settings;

	private readonly List<CompanionMode> _modes = [];
	private readonly List<HobbyPlan> _plans = [];

	public CompanionModes(CompanionProfile profile, CompanionSettings settings)
	{
		_profile = profile;
		_settings = settings;

		LoadModes();
		LoadPlans();
	}

	/// <summary>Raised after the user changed a mode or a hobby's plan.</summary>
	public event Action? Changed;

	/// <summary>The built-in modes first, then the user's own.</summary>
	public IReadOnlyList<CompanionMode> All => _modes;

	/// <param name="hobbyIndex">The hobby's position in the profile.</param>
	public HobbyPlan GetPlan(int hobbyIndex)
	{
		return _plans[hobbyIndex];
	}

	/// <param name="hobbyIndex">The hobby's position in the profile.</param>
	public CompanionMode GetModeOf(int hobbyIndex)
	{
		return Find(_plans[hobbyIndex].ModeName) ?? _modes[0];
	}

	/// <summary>Returns the positions of all hobbies that the companion may choose by itself.</summary>
	public int[] GetHobbiesToChooseFrom()
	{
		return Enumerable.Range(0, _plans.Count)
			.Where(index => GetModeOf(index).CanStartByItself)
			.ToArray();
	}

	public bool IsBuiltIn(CompanionMode mode)
	{
		return _profile.Modes.Any(builtIn => builtIn.Name == mode.Name);
	}

	/// <summary>Creates a mode with ordinary rules, which the user can then change.</summary>
	/// <returns>The new mode, or null if the name is empty or already used.</returns>
	public CompanionMode? Add(string name)
	{
		name = name.Trim();

		if (name.Length == 0 || _modes.Any(mode => mode.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
		{
			return null;
		}

		var newMode = new CompanionMode { Name = name };
		_modes.Add(newMode);
		SaveModes();

		return newMode;
	}

	/// <summary>Removes a mode the user made. Its hobbies return to the mode they had in the profile.</summary>
	public void Remove(CompanionMode mode)
	{
		if (IsBuiltIn(mode) || !_modes.Remove(mode))
		{
			return;
		}

		for (int i = 0; i < _plans.Count; i++)
		{
			if (_plans[i].ModeName == mode.Name)
			{
				_plans[i] = _plans[i] with { ModeName = _profile.Hobbies[i].ModeName };
			}
		}

		SavePlans();
		SaveModes();
	}

	/// <summary>Call this after changing the rules of one or more modes.</summary>
	public void SaveModes()
	{
		var savedModes = new Dictionary();

		foreach (CompanionMode mode in _modes)
		{
			savedModes[mode.Name] = new Dictionary
			{
				[EndsByItselfKey] = mode.EndsByItself,
				[CanStartByItselfKey] = mode.CanStartByItself,
				[ShortestCommentKey] = mode.ShortestCommentMinutes,
				[LongestCommentKey] = mode.LongestCommentMinutes,
			};
		}

		_settings.Modes = savedModes;
		Changed?.Invoke();
	}

	/// <param name="hobbyIndex">The hobby's position in the profile.</param>
	/// <param name="plan">The new plan for this hobby.</param>
	public void SetPlan(int hobbyIndex, HobbyPlan plan)
	{
		_plans[hobbyIndex] = plan;

		SavePlans();
		Changed?.Invoke();
	}

	private void LoadModes()
	{
		foreach (CompanionMode builtIn in _profile.Modes)
		{
			// Work on a copy, so the profile keeps the developer's values.
			_modes.Add((CompanionMode)builtIn.Duplicate());
		}

		foreach ((Variant name, Variant saved) in _settings.Modes)
		{
			CompanionMode? mode = Find(name.AsString());

			if (mode == null)
			{
				mode = new CompanionMode { Name = name.AsString() };
				_modes.Add(mode);
			}

			Dictionary values = saved.AsGodotDictionary();
			mode.EndsByItself = values.GetValueOrDefault(EndsByItselfKey, mode.EndsByItself).AsBool();
			mode.CanStartByItself = values.GetValueOrDefault(CanStartByItselfKey, mode.CanStartByItself).AsBool();
			mode.ShortestCommentMinutes = values.GetValueOrDefault(ShortestCommentKey, mode.ShortestCommentMinutes).AsInt32();
			mode.LongestCommentMinutes = values.GetValueOrDefault(LongestCommentKey, mode.LongestCommentMinutes).AsInt32();
		}
	}

	private void LoadPlans()
	{
		Dictionary savedPlans = _settings.HobbyPlans;

		foreach (CompanionHobby hobby in _profile.Hobbies)
		{
			Dictionary values = savedPlans.GetValueOrDefault(hobby.Name, new Dictionary()).AsGodotDictionary();
			string modeName = values.GetValueOrDefault(ModeKey, hobby.ModeName).AsString();

			_plans.Add(new HobbyPlan(
				Find(modeName) == null ? hobby.ModeName : modeName,
				values.GetValueOrDefault(ShortestMinutesKey, hobby.ShortestMinutes).AsInt32(),
				values.GetValueOrDefault(LongestMinutesKey, hobby.LongestMinutes).AsInt32()));
		}
	}

	private void SavePlans()
	{
		var savedPlans = new Dictionary();

		for (int i = 0; i < _plans.Count; i++)
		{
			savedPlans[_profile.Hobbies[i].Name] = new Dictionary
			{
				[ModeKey] = _plans[i].ModeName,
				[ShortestMinutesKey] = _plans[i].ShortestMinutes,
				[LongestMinutesKey] = _plans[i].LongestMinutes,
			};
		}

		_settings.HobbyPlans = savedPlans;
	}

	private CompanionMode? Find(string name)
	{
		return _modes.Find(mode => mode.Name == name);
	}
}
