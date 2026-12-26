using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CompanionApp.Common.Utilities;

/// <summary>Picks random texts without repeating the same one twice in a row.</summary>
public sealed class RandomPicker
{
	private string? _lastPick;

	/// <returns>One of the options, or null if there are none.</returns>
	public string? Pick(IReadOnlyCollection<string> options)
	{
		if (options.Count == 0)
		{
			return null;
		}

		string[] freshOptions = options.Where(option => option != _lastPick).ToArray();

		if (freshOptions.Length > 0)
		{
			_lastPick = freshOptions[GD.RandRange(0, freshOptions.Length - 1)];
		}

		return _lastPick;
	}
}
