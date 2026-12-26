using System;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace CompanionApp.Common.Utilities;

/// <summary>
/// Checks that the nodes and resources a script needs were linked in the Inspector.
/// Without this check, a missing link would leave the app running half-working.
/// </summary>
public static class SceneLinks
{
	/// <summary>Shows a clear message and closes the app if the link is missing.</summary>
	/// <param name="owner">The node whose script needs the link.</param>
	/// <param name="link">The linked node or resource.</param>
	/// <param name="linkName">The name of the property, as shown in the Inspector.</param>
	/// <exception cref="InvalidOperationException">
	/// The link is missing. This stops the calling method, so it never uses the missing link.
	/// </exception>
	public static void Require(Node owner, GodotObject? link, string linkName)
	{
		if (!GodotObject.IsInstanceValid(link))
		{
			StopApp(owner, $"{owner.Name}: '{linkName}' is not linked. Set it in the Inspector.");
		}
	}

	/// <summary>Shows a message and closes the app, for mistakes it cannot safely continue with.</summary>
	/// <exception cref="InvalidOperationException">Always, to stop the calling method.</exception>
	[DoesNotReturn]
	public static void StopApp(Node owner, string message)
	{
		OS.Alert(message, "The app cannot start");
		owner.GetTree().Quit(exitCode: 1);

		throw new InvalidOperationException(message);
	}
}
