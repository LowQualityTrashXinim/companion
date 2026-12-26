using Godot;

namespace CompanionApp.Contents.Companions.Behavior;

/// <summary>How many seconds the companion needs to finish its work after the user is done.</summary>
public sealed record FinishDelay(bool IsOn, int ShortestSeconds, int LongestSeconds)
{
	public static readonly FinishDelay None = new(false, 0, 0);

	/// <summary>Returns a random time within the range, but never less than a moment.</summary>
	public double PickSeconds()
	{
		double shortest = Mathf.Min(ShortestSeconds, LongestSeconds);
		double longest = Mathf.Max(ShortestSeconds, LongestSeconds);

		return Mathf.Max(GD.RandRange(shortest, longest), 0.1);
	}
}
