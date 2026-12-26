using System.Collections.Generic;
using System.Linq;
using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Common.Drawing;

/// <summary>
/// A character made of separate parts. It breathes, blinks, looks around and swings its hair by itself.
/// Its poses are made in Godot's Animation panel. Every link below is optional: what a character does not have, does not move.
/// </summary>
public partial class Puppet : CompanionDrawing
{
	private const string RestPose = "RESET";
	private const double BlinkSeconds = 0.26;

	// Room for small movements, so the outline does not have to change with every breath.
	private const float OutlineRoom = 10f;

	private readonly RandomNumberGenerator _random = new();
	private readonly Dictionary<PuppetPart, Vector2> _irisHomes = [];

	private List<PuppetPart> _parts = [];
	private Vector2[] _outline = [];
	private bool _isOutlineStretched;

	private StringName _pose = "";
	private Transform2D _torsoPose;
	private Transform2D _headPose;
	private double _secondsSincePose;

	private double _time;
	private double _timeSinceMove;
	private double _nextBlink = 2.0;
	private float _eyeSmile;
	private Vector2 _look;
	private Vector2 _lookTarget;
	private Vector2I _windowPosition;
	private double _secondsSinceWindowMoved;

	/// <summary>
	/// Holds the poses. Each one is an animation with the same name as in the companion's profile, such as "talk".
	/// The animation named RESET is how the character stands when nothing else is set.
	/// </summary>
	[Export]
	public AnimationPlayer? Poses { get; set; }

	/// <summary>How long it takes to change from one pose to another.</summary>
	[Export]
	public float PoseChangeSeconds { get; set; } = 0.3f;

	/// <summary>Shown when the profile asks for a pose this character does not have.</summary>
	[Export]
	public StringName IdlePose { get; set; } = "idle";

	/// <summary>
	/// How often the character moves while nothing much happens. Lower uses less of the graphics card.
	/// It always moves smoothly while it is touched, looks around or changes its pose.
	/// </summary>
	[Export]
	public float CalmPicturesPerSecond { get; set; } = 12f;

	[ExportGroup("Set by poses")]

	/// <summary>Shows the happy eyes. During petting they are always shown.</summary>
	[Export]
	public bool IsHappy { get; set; }

	/// <summary>Turn off in poses where the character looks at something else, such as a book.</summary>
	[Export]
	public bool FollowsMouse { get; set; } = true;

	/// <summary>Where the character looks when it does not look at the mouse. (0, 1) is down.</summary>
	[Export]
	public Vector2 RestLook { get; set; }

	[ExportGroup("Body")]

	/// <summary>Breathes. Holds everything except the legs.</summary>
	[Export]
	public Node2D? Torso { get; set; }

	/// <summary>Turns towards the mouse. Its position is the neck.</summary>
	[Export]
	public Node2D? Head { get; set; }

	/// <summary>The middle of the head, seen from the neck.</summary>
	[Export]
	public Vector2 HeadCenter { get; set; } = new(0f, -110f);

	/// <summary>Half the width and half the height of the head.</summary>
	[Export]
	public Vector2 HeadSize { get; set; } = new(130f, 140f);

	/// <summary>How far the head tilts to each side, in degrees.</summary>
	[Export]
	public float HeadTilt { get; set; } = 4.5f;

	/// <summary>The same during petting.</summary>
	[Export]
	public float PettedHeadTilt { get; set; } = 9f;

	[ExportGroup("Eyes")]

	/// <summary>Everything that is hidden while the eyes are closed.</summary>
	[Export]
	public Godot.Collections.Array<PuppetPart> OpenEyeParts { get; set; } = [];

	/// <summary>The parts that move towards the mouse.</summary>
	[Export]
	public Godot.Collections.Array<PuppetPart> Irises { get; set; } = [];

	[Export]
	public Godot.Collections.Array<PuppetPart> ClosedEyes { get; set; } = [];

	[Export]
	public Godot.Collections.Array<PuppetPart> HappyEyes { get; set; } = [];

	/// <summary>How far the irises can move, in the art's pixels.</summary>
	[Export]
	public Vector2 IrisReach { get; set; } = new(5f, 3f);

	public override bool IsPetted { get; set; }

	private bool IsBlinking => _time >= _nextBlink;

	/// <summary>True while the changes are too slow to notice a lower number of pictures.</summary>
	private bool IsCalm => !IsPetted
		&& !IsBlinking
		&& _secondsSincePose > PoseChangeSeconds
		&& _secondsSinceWindowMoved > 0.5
		&& _look.DistanceTo(_lookTarget) < 0.02f
		&& _parts.All(part => part.SwingSpeed < 25f);

	public override void _Ready()
	{
		_parts = FindChildren("*", nameof(MeshInstance2D), owned: false).OfType<PuppetPart>().ToList();
		_torsoPose = Torso?.Transform ?? Transform2D.Identity;
		_headPose = Head?.Transform ?? Transform2D.Identity;
		_windowPosition = GetWindow().Position;

		foreach (PuppetPart iris in Irises)
		{
			_irisHomes[iris] = iris.Position;
		}

		PlacePartsOnHead();

		if (Poses != null)
		{
			PreparePoses(Poses);
		}

		Move(0f);
	}

	public override void _Process(double delta)
	{
		_timeSinceMove += delta;
		NoticeWindowMoving(delta);

		// The look is checked every time, so the character reacts at once when the mouse comes near.
		_lookTarget = FindLookTarget();

		if (IsCalm && _timeSinceMove * CalmPicturesPerSecond < 1.0)
		{
			return;
		}

		// After a long pause, the character goes on from where it was instead of jumping ahead.
		Move((float)Mathf.Min(_timeSinceMove, 0.15));
		_timeSinceMove = 0.0;
	}

	public override bool Has(StringName animation)
	{
		return Poses?.HasAnimation(animation) == true;
	}

	public override void Play(StringName animation)
	{
		if (Poses == null)
		{
			return;
		}

		StringName pose = FindPose(Poses, animation);

		if (pose != _pose && Poses.HasAnimation(pose))
		{
			_pose = pose;
			_secondsSincePose = 0.0;
			Poses.Play(pose, PoseChangeSeconds);
		}
	}

	private void PreparePoses(AnimationPlayer poses)
	{
		// The puppet moves the poses itself, so everything changes in the same picture.
		poses.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;

		// Whatever a pose leaves out goes back to the RESET animation, also things that are only on or off.
		poses.Deterministic = true;
		poses.CallbackModeDiscrete = AnimationMixer.AnimationCallbackModeDiscrete.ForceContinuous;

		foreach (string name in poses.GetAnimationList())
		{
			Animation pose = poses.GetAnimation(name);

			// Godot does not fade into an animation that is already over, so a still pose has to repeat.
			if (pose.Length < PoseChangeSeconds)
			{
				pose.LoopMode = Animation.LoopModeEnum.Linear;
			}
		}
	}

	private StringName FindPose(AnimationPlayer poses, StringName animation)
	{
		if (poses.HasAnimation(animation))
		{
			return animation;
		}

		return poses.HasAnimation(IdlePose) ? IdlePose : RestPose;
	}

	private void PlacePartsOnHead()
	{
		if (Head == null)
		{
			return;
		}

		foreach (PuppetPart part in _parts.Where(part => Head == part || Head.IsAncestorOf(part)))
		{
			Vector2 center = part.GlobalTransform.AffineInverse() * (Head.GlobalTransform * HeadCenter);
			part.PlaceOnHead(center, HeadSize);
		}
	}

	private void NoticeWindowMoving(double delta)
	{
		Vector2I position = GetWindow().Position;

		_secondsSinceWindowMoved = position == _windowPosition ? _secondsSinceWindowMoved + delta : 0.0;
		_windowPosition = position;
	}

	private void Move(float step)
	{
		_time += step;
		_secondsSincePose += step;

		MovePose(step);
		MoveBody(step);
		MoveEyes(step);
		SwingLooseParts(step);
		UpdateOutline();
	}

	/// <summary>Breathing and looking come on top of the pose, so the pose is put back before it moves on.</summary>
	private void MovePose(float step)
	{
		SetBody(_torsoPose, _headPose);
		Poses?.Advance(step);

		_torsoPose = Torso?.Transform ?? _torsoPose;
		_headPose = Head?.Transform ?? _headPose;
	}

	private void MoveBody(float step)
	{
		float breath = Mathf.Sin((float)_time * 1.9f);
		float sway = Mathf.Sin((float)_time * 0.7f);

		_look = _look.Lerp(_lookTarget, Follow(step, 7f));

		float torsoTurn = Mathf.DegToRad((sway * 0.6f) + (_look.X * 1.6f));
		float headTurn = Mathf.DegToRad((sway * 0.8f) + (_look.X * (IsPetted ? PettedHeadTilt : HeadTilt)));
		var chest = new Vector2(1f - (breath * 0.004f), 1f + (breath * 0.009f));

		SetBody(_torsoPose * new Transform2D(torsoTurn, chest, 0f, Vector2.Zero), _headPose * new Transform2D(headTurn, Vector2.Zero));

		foreach (PuppetPart part in _parts)
		{
			part.Turn(_look);
		}
	}

	private void SetBody(Transform2D torso, Transform2D head)
	{
		if (Torso != null)
		{
			Torso.Transform = torso;
		}

		if (Head != null)
		{
			Head.Transform = head;
		}
	}

	private Vector2 FindLookTarget()
	{
		if (IsPetted)
		{
			return new Vector2(FindPettingSide(), -0.15f);
		}

		Vector2 toMouse = FollowsMouse ? FindLook(HeadArea.GetCenter()) : Vector2.Zero;

		return toMouse == Vector2.Zero ? RestLook : toMouse;
	}

	private void MoveEyes(float step)
	{
		_eyeSmile = Mathf.Lerp(_eyeSmile, IsHappy || IsPetted ? 1f : 0f, Follow(step, 14f));

		float openness = Mathf.Min(FindBlink(), 1f - _eyeSmile);
		bool isHappy = _eyeSmile > 0.6f && HappyEyes.Count > 0;
		bool isClosed = !isHappy && openness < 0.35f;

		foreach (PuppetPart part in OpenEyeParts)
		{
			part.Open(openness);
			part.Visible = !isHappy && !isClosed;
		}

		foreach (PuppetPart part in ClosedEyes)
		{
			part.Visible = isClosed;
		}

		foreach (PuppetPart part in HappyEyes)
		{
			part.Visible = isHappy;
		}

		foreach ((PuppetPart iris, Vector2 home) in _irisHomes)
		{
			iris.Position = home + (_look * IrisReach);
		}
	}

	/// <summary>Returns how far the eyes are open. They close briefly every few seconds.</summary>
	private float FindBlink()
	{
		double sinceBlink = _time - _nextBlink;

		if (sinceBlink > BlinkSeconds)
		{
			_nextBlink = _time + _random.RandfRange(2f, 6f);
		}

		return sinceBlink is < 0.0 or > BlinkSeconds
			? 1f
			: Mathf.Abs(((float)(sinceBlink / BlinkSeconds) * 2f) - 1f);
	}

	private void SwingLooseParts(float step)
	{
		float wind = Mathf.Sin((float)_time * 1.3f) * 4f;

		// When the user moves the window, the hair stays behind for a moment.
		float windowShift = _windowPosition.X / GlobalScale.X;

		foreach (PuppetPart part in _parts.Where(part => part.Swing != 0f))
		{
			float turnShift = _look.X * (part.Depth + 14f);
			part.SwingAfter(ToLocal(part.GlobalPosition).X + turnShift + windowShift, wind, step);
		}
	}

	/// <summary>
	/// Windows does not draw anything outside the outline, so it grows as soon as something would stick out.
	/// Once the character is calm, it becomes tight again.
	/// </summary>
	private void UpdateOutline()
	{
		Vector2[] shape = FindShape();

		if (shape.Length == 0)
		{
			return;
		}

		bool isTooSmall = _outline.Length == 0 || shape.Any(point => !Geometry2D.IsPointInPolygon(point, _outline));

		if (isTooSmall)
		{
			_isOutlineStretched = _outline.Length > 0;
			shape = Geometry2D.ConvexHull([.. _outline, .. SpriteOutline.Grow(shape, OutlineRoom)]);
		}
		else if (_isOutlineStretched && IsCalm)
		{
			_isOutlineStretched = false;
			shape = SpriteOutline.Grow(shape, OutlineRoom);
		}
		else
		{
			return;
		}

		_outline = shape;
		AnnounceOutline(shape);
	}

	/// <summary>Finds one outline around all visible parts, in the art's pixels.</summary>
	private Vector2[] FindShape()
	{
		Transform2D toArt = GlobalTransform.AffineInverse();
		List<Vector2> points = [];

		foreach (PuppetPart part in _parts.Where(part => part.IsVisibleInTree()))
		{
			points.AddRange(toArt * part.GlobalTransform * part.GetOutline());
		}

		return points.Count < 3 ? [] : Geometry2D.ConvexHull(points.ToArray());
	}

	/// <summary>Returns how much of the remaining way to go in this step, so the speed does not depend on the frame rate.</summary>
	private static float Follow(float step, float speed)
	{
		return 1f - Mathf.Exp(-speed * step);
	}
}
