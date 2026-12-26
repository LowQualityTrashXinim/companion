using System.Collections.Generic;
using Godot;

namespace CompanionApp.Common.Utilities;

/// <summary>Finds the outline of drawn art, so nobody has to trace it by hand.</summary>
public static class SpriteOutline
{
	// Pixels fainter than this count as empty. The range is 0 to 255.
	private const byte VisibleAlpha = 10;

	private const int BytesPerPixel = 4;
	private const int AlphaByte = 3;

	/// <summary>Returns one outline that goes around every frame of an animation.</summary>
	/// <param name="frames">The sprite sheets.</param>
	/// <param name="animation">Which animation to go around.</param>
	/// <param name="canvasSize">Size of the area in which every frame is centered.</param>
	/// <returns>The corner points, or an empty list if every frame is empty.</returns>
	public static Vector2[] Trace(SpriteFrames frames, StringName animation, Vector2I canvasSize)
	{
		var edgePoints = new List<Vector2>();
		var tracedTextures = new HashSet<Texture2D>();

		for (int i = 0; i < frames.GetFrameCount(animation); i++)
		{
			Texture2D? texture = frames.GetFrameTexture(animation, i);

			// An animation can use the same picture several times.
			if (texture != null && tracedTextures.Add(texture))
			{
				AddEdgePoints(edgePoints, texture, canvasSize);
			}
		}

		return edgePoints.Count == 0 ? [] : Geometry2D.ConvexHull(edgePoints.ToArray());
	}

	/// <summary>Returns the outline of one picture.</summary>
	/// <returns>The corner points, counted from the picture's top left corner, or an empty list if it is empty.</returns>
	public static Vector2[] Trace(Texture2D texture)
	{
		var edgePoints = new List<Vector2>();
		AddEdgePoints(edgePoints, texture, (Vector2I)texture.GetSize());

		return edgePoints.Count == 0 ? [] : Geometry2D.ConvexHull(edgePoints.ToArray());
	}

	/// <summary>Moves an outline outwards, to leave some space around the art.</summary>
	public static Vector2[] Grow(Vector2[] outline, float distance)
	{
		return outline.Length == 0 ? outline : Geometry2D.OffsetPolygon(outline, distance, Geometry2D.PolyJoinType.Round)[0];
	}

	/// <summary>Adds the leftmost and rightmost visible pixel of every row.</summary>
	private static void AddEdgePoints(List<Vector2> points, Texture2D texture, Vector2I canvasSize)
	{
		using Image image = texture.GetImage();

		if (image.IsCompressed())
		{
			image.Decompress();
		}

		image.Convert(Image.Format.Rgba8);

		byte[] pixels = image.GetData();
		int width = image.GetWidth();
		Vector2 offset = (Vector2)(canvasSize - image.GetSize()) / 2f;

		for (int y = 0; y < image.GetHeight(); y++)
		{
			int left = 0;
			int right = width - 1;

			while (left < width && !IsVisible(left, y))
			{
				left++;
			}

			if (left == width)
			{
				continue;
			}

			while (!IsVisible(right, y))
			{
				right--;
			}

			points.Add(offset + new Vector2(left, y));
			points.Add(offset + new Vector2(left, y + 1));
			points.Add(offset + new Vector2(right + 1, y));
			points.Add(offset + new Vector2(right + 1, y + 1));
		}

		bool IsVisible(int x, int y)
		{
			return pixels[(((y * width) + x) * BytesPerPixel) + AlphaByte] >= VisibleAlpha;
		}
	}
}
