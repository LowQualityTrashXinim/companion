namespace CompanionApp.Contents.Companions.Behavior;

/// <summary>How one hobby is done: under which mode, and for how long if that mode ends by itself.</summary>
public sealed record HobbyPlan(string ModeName, int ShortestMinutes, int LongestMinutes);
