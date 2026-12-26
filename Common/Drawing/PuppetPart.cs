using System;
using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Common.Drawing;

/// <summary>
/// One drawn part of a <see cref="Puppet"/>, such as a strand of hair. The picture is put on a grid of points,
/// so it can bend and turn. This node's position is the part's pivot: the point where it is attached.
/// </summary>
[Tool]
public partial class PuppetPart : MeshInstance2D
{
	private const string ShaderPath = "res://Common/Drawing/puppet_part.gdshader";
	private const int GridCells = 8;

	private static readonly StringName TurnName = "turn";
	private static readonly StringName BendName = "bend";
	private static readonly StringName OpennessName = "openness";

	private readonly ShaderMaterial _material = new();

	private Vector2[] _outline = [];
	private Vector2 _headCenter;
	private Vector2 _headSize = Vector2.One;
	private Vector2 _turn;
	private float _bend;
	private float _looseEnd;
	private float _looseEndSpeed;
	private bool _hasLooseEnd;
	private float _presence = 1f;

	/// <summary>Where the picture's top left corner is, seen from the pivot.</summary>
	[Export]
	public Vector2 PictureOffset { get; set; }

	/// <summary>How far the part sticks out when the head turns. High for the nose, negative for hair behind the head.</summary>
	[Export]
	public float Depth { get; set; }

	/// <summary>
	/// How visible the part is: 1 is fully visible and 0 is gone. Set this in poses to let something appear,
	/// such as a book. Unlike 'Visible', it fades gently from one pose to the next.
	/// </summary>
	[Export(PropertyHint.Range, "0,1")]
	public float Presence
	{
		get => _presence;
		set
		{
			_presence = value;
			Visible = value > 0.01f;
			SelfModulate = SelfModulate with { A = Mathf.Clamp(value, 0f, 1f) };
		}
	}

	[ExportGroup("Swinging")]

	/// <summary>How much the loose end swings. 0 for parts that do not move by themselves.</summary>
	[Export]
	public float Swing { get; set; }

	/// <summary>Higher values swing back faster, like short or stiff hair.</summary>
	[Export]
	public float Stiffness { get; set; } = 60f;

	/// <summary>Higher values stop swinging sooner.</summary>
	[Export]
	public float Damping { get; set; } = 7f;

	/// <summary>From the pivot to the loose end, in the art's pixels. Negative if the part points up.</summary>
	[Export]
	public float SwingLength { get; set; } = 100f;

	/// <summary>The loose end never moves further to one side than this, in the art's pixels.</summary>
	[Export]
	public float SwingLimit { get; set; } = 45f;

	/// <summary>How fast the loose end is swinging, in the art's pixels per second.</summary>
	public float SwingSpeed => Mathf.Abs(_looseEndSpeed);

	public override void _Ready()
	{
		if (Texture == null)
		{
			GD.PushWarning($"The puppet part '{Name}' has no picture. Set 'Texture' in the Inspector.");
			return;
		}

		_material.Shader = GD.Load<Shader>(ShaderPath);
		_material.SetShaderParameter("depth", Depth);
		_material.SetShaderParameter("bend_length", SwingLength);

		Mesh = CreateGrid(Texture.GetSize());
		Material = _material;

		if (!Engine.IsEditorHint())
		{
			_outline = new Transform2D(0f, PictureOffset) * SpriteOutline.Trace(Texture);
		}
	}

	/// <summary>The mesh and the material are made when the part appears, so the scene file does not need to store them.</summary>
	public override void _ValidateProperty(Godot.Collections.Dictionary property)
	{
		if (property["name"].AsStringName() == PropertyName.Mesh || property["name"].AsStringName() == PropertyName.Material)
		{
			property["usage"] = (int)PropertyUsageFlags.None;
		}
	}

	/// <summary>Tells the part which round shape it is on, so it turns together with the rest of the head.</summary>
	/// <param name="center">The middle of the head, seen from this part's pivot.</param>
	/// <param name="size">The head's half width and half height.</param>
	public void PlaceOnHead(Vector2 center, Vector2 size)
	{
		_headCenter = center;
		_headSize = size;
		_material.SetShaderParameter("round_center", center);
		_material.SetShaderParameter("round_size", size);
	}

	/// <param name="direction">Where the head points. -1 is left or up, 1 is right or down.</param>
	public void Turn(Vector2 direction)
	{
		if (Depth != 0f)
		{
			_turn = direction;
			_material.SetShaderParameter(TurnName, direction);
		}
	}

	/// <param name="openness">1 is open and 0 is closed.</param>
	public void Open(float openness)
	{
		_material.SetShaderParameter(OpennessName, openness);
	}

	/// <summary>Lets the loose end follow the pivot with a delay, like hair on a moving head.</summary>
	/// <param name="pivot">Where the pivot is now, sideways.</param>
	/// <param name="wind">A gentle push, so the hair is never completely still.</param>
	/// <param name="delta">Seconds since the last time.</param>
	public void SwingAfter(float pivot, float wind, float delta)
	{
		// Small steps keep the swinging stable, even at a low frame rate.
		const int SmallSteps = 4;

		if (Swing == 0f)
		{
			return;
		}

		if (!_hasLooseEnd)
		{
			_looseEnd = pivot;
			_hasLooseEnd = true;
		}

		float step = delta / SmallSteps;
		float reach = SwingLimit / Mathf.Abs(Swing);

		for (int i = 0; i < SmallSteps; i++)
		{
			_looseEndSpeed += (((pivot + wind - _looseEnd) * Stiffness) - (_looseEndSpeed * Damping)) * step;
			_looseEnd = Mathf.Clamp(_looseEnd + (_looseEndSpeed * step), pivot - reach, pivot + reach);
		}

		_bend = (_looseEnd - pivot) * Swing;
		_material.SetShaderParameter(BendName, _bend);
	}

	/// <summary>Returns the corner points of the visible picture as it is bent and turned now, seen from the pivot.</summary>
	public Vector2[] GetOutline()
	{
		return Array.ConvertAll(_outline, Deform);
	}

	/// <summary>Moves a point the same way as puppet_part.gdshader does. Change both together.</summary>
	private Vector2 Deform(Vector2 point)
	{
		float looseness = Mathf.Clamp(point.Y / SwingLength, 0f, 1f);
		point.X += _bend * looseness * looseness;

		Vector2 fromCenter = (point - _headCenter) / _headSize;
		return point + (_turn * Depth * Mathf.Max(0f, 1f - (0.5f * fromCenter.LengthSquared())));
	}

	private ArrayMesh CreateGrid(Vector2 size)
	{
		var tool = new SurfaceTool();
		tool.Begin(Godot.Mesh.PrimitiveType.Triangles);

		for (int row = 0; row <= GridCells; row++)
		{
			for (int column = 0; column <= GridCells; column++)
			{
				Vector2 place = new Vector2(column, row) / GridCells;
				Vector2 point = PictureOffset + (place * size);

				tool.SetUV(place);
				tool.AddVertex(new Vector3(point.X, point.Y, 0f));
			}
		}

		for (int row = 0; row < GridCells; row++)
		{
			for (int column = 0; column < GridCells; column++)
			{
				int corner = (row * (GridCells + 1)) + column;
				int below = corner + GridCells + 1;

				foreach (int index in (int[])[corner, corner + 1, below, corner + 1, below + 1, below])
				{
					tool.AddIndex(index);
				}
			}
		}

		return tool.Commit();
	}
}
