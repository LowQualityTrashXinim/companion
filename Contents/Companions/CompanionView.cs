using System;
using System.Collections.Generic;
using CompanionApp.Common.Utilities;
using CompanionApp.Contents.Companions.Profile;
using Godot;

namespace CompanionApp.Contents.Companions;

/// <summary>
/// Shows the companion. The rest of the app only asks it to play an animation,
/// so the art technique can be replaced here without changing anything else.
/// </summary>
public partial class CompanionView : Node2D
{
	private readonly Dictionary<StringName, Vector2[]> _knownOutlines = [];

	private SpriteFrames _frames = new();
	private Vector2I _frameSize;
	private Rect2 _headArea;
	private float _swayReach;
	private float _sway;
	private bool _isSwaying;

	/// <summary>Raised with the new outline, in window pixels, when the animation or the size changes.</summary>
	public event Action<Vector2[]>? OutlineChanged;

	[Export]
	public AnimatedSprite2D Body { get; set; } = null!;

	/// <summary>Drawn on top of the body. Only visible for animations that have pupils.</summary>
	[Export]
	public AnimatedSprite2D Pupils { get; set; } = null!;

	/// <summary>Extra space around the art that still belongs to the companion, in window pixels.</summary>
	[Export]
	public float OutlineMargin { get; set; } = 6f;

	/// <summary>How far the pupils can move from their drawn position, in the art's pixels.</summary>
	[Export]
	public float PupilReach { get; set; } = 5f;

	/// <summary>How close the mouse must be before the companion looks at it. 1 is the companion's own height.</summary>
	[Export]
	public float LookDistance { get; set; } = 1f;

	[Export]
	public float PupilSpeed { get; set; } = 40f;

	/// <summary>How quickly the head follows the mouse. Higher is quicker.</summary>
	[Export]
	public float SwaySpeed { get; set; } = 9f;

	/// <summary>While on, the head leans towards the mouse. When turned off, it returns gently.</summary>
	public bool IsSwaying
	{
		get => _isSwaying;
		set
		{
			_isSwaying = value;
			UpdateProcessing();
			AnnounceOutline();
		}
	}

	private bool IsUpright => !_isSwaying && _sway == 0f;

	/// <summary>How many window pixels one pixel of the art takes up.</summary>
	private float ArtScale => GetViewportRect().Size.Y / Mathf.Max(_frameSize.Y, 1);

	public override void _Ready()
	{
		SceneLinks.Require(this, Body, nameof(Body));
		SceneLinks.Require(this, Pupils, nameof(Pupils));

		Body.FrameChanged += MatchPupilsToBody;
		GetViewport().SizeChanged += FitToWindow;
		SetProcess(false);
	}

	public override void _ExitTree()
	{
		GetViewport().SizeChanged -= FitToWindow;
	}

	/// <summary>Only runs while the pupils or the head can move.</summary>
	public override void _Process(double delta)
	{
		if (Pupils.Visible)
		{
			MovePupils((float)delta);
		}

		if (!IsUpright)
		{
			MoveHead((float)delta);
		}
	}

	/// <param name="windowPosition">A position in window pixels.</param>
	public bool IsOnHead(Vector2 windowPosition)
	{
		return _headArea.HasPoint(windowPosition / ArtScale);
	}

	private void MovePupils(float delta)
	{
		Vector2 target = FindPupilTarget();

		// Nothing is redrawn while the pupils are already in place.
		if (Pupils.Offset != target)
		{
			Pupils.Offset = Pupils.Offset.MoveToward(target, PupilSpeed * delta);
		}
	}

	private void MoveHead(float delta)
	{
		float target = _isSwaying ? FindSwayTarget() : 0f;
		float sway = Mathf.Lerp(_sway, target, 1f - Mathf.Exp(-SwaySpeed * delta));

		// Nothing is redrawn once the head has arrived.
		if (Mathf.Abs(target - sway) < 0.1f)
		{
			sway = target;
		}

		if (sway == _sway)
		{
			return;
		}

		_sway = sway;
		UpdateTransform();

		if (IsUpright)
		{
			UpdateProcessing();
			AnnounceOutline();
		}
	}

	public void SetArt(CompanionProfile profile)
	{
		_frames = profile.Frames;
		_frameSize = profile.GetFrameSize();
		_headArea = profile.HeadArea.HasArea() ? profile.HeadArea : new Rect2(0f, 0f, _frameSize.X, _frameSize.Y / 2f);
		_swayReach = profile.HeadSway;
		_knownOutlines.Clear();

		Body.SpriteFrames = _frames;
		Pupils.SpriteFrames = _frames;
		TextureFilter = profile.IsPixelArt ? TextureFilterEnum.Nearest : TextureFilterEnum.Linear;

		FitToWindow();
	}

	public void Play(StringName animation)
	{
		if (Body.IsPlaying() && Body.Animation == animation)
		{
			return;
		}

		ShowPupilsFor(animation);
		Body.Play(animation);
		MatchPupilsToBody();

		AnnounceOutline();
	}

	private void FitToWindow()
	{
		UpdateTransform();
		AnnounceOutline();
	}

	private void UpdateTransform()
	{
		Transform = CreateTransform(_sway);
	}

	/// <summary>Fits the art into the window and leans it sideways. The feet stay in place and the head moves the most.</summary>
	/// <param name="sway">How far the top moves, in the art's pixels.</param>
	private Transform2D CreateTransform(float sway)
	{
		float scale = ArtScale;
		float lean = sway / Mathf.Max(_frameSize.Y, 1);
		Vector2 center = GetViewportRect().Size / 2f;

		return new Transform2D(
			new Vector2(scale, 0f),
			new Vector2(-lean * scale, scale),
			center + new Vector2(sway * scale / 2f, 0f));
	}

	private void AnnounceOutline()
	{
		if (!Body.IsPlaying())
		{
			return;
		}

		// The outline counts from the frame's corner, but sprites are drawn around their center.
		Vector2[] artOutline = new Transform2D(0f, -(Vector2)_frameSize / 2f) * GetOutline(Body.Animation);
		Vector2[] windowOutline = CreateTransform(0f) * artOutline;

		if (!IsUpright)
		{
			// Windows does not draw anything outside the outline, so it must cover the whole sway.
			Vector2[] leftmost = CreateTransform(-_swayReach) * artOutline;
			Vector2[] rightmost = CreateTransform(_swayReach) * artOutline;
			windowOutline = Geometry2D.ConvexHull([.. leftmost, .. rightmost]);
		}

		OutlineChanged?.Invoke(SpriteOutline.Grow(windowOutline, OutlineMargin));
	}

	private void UpdateProcessing()
	{
		SetProcess(Pupils.Visible || !IsUpright);
	}

	private void ShowPupilsFor(StringName animation)
	{
		StringName pupilAnimation = animation + CompanionProfile.PupilsSuffix;
		bool hasPupils = _frames.HasAnimation(pupilAnimation);

		if (hasPupils)
		{
			Pupils.Animation = pupilAnimation;
		}

		Pupils.Visible = hasPupils;
		Pupils.Offset = Vector2.Zero;
		UpdateProcessing();
	}

	private void MatchPupilsToBody()
	{
		if (Pupils.Visible)
		{
			Pupils.Frame = Body.Frame;
		}
	}

	private Vector2 FindPupilTarget()
	{
		Window window = GetWindow();
		Vector2 center = window.Position + ((Vector2)window.Size / 2f);
		Vector2 toMouse = DisplayServer.MouseGetPosition() - center;

		if (toMouse.Length() > window.Size.Y * LookDistance)
		{
			return Vector2.Zero;
		}

		// Full reach at the companion's edge, less when the mouse is right in front of it.
		Vector2 direction = toMouse / (window.Size.Y / 2f);
		return (direction.LimitLength() * PupilReach).Round();
	}

	private float FindSwayTarget()
	{
		float mouse = GetViewport().GetMousePosition().X / ArtScale;
		float side = (mouse - _headArea.GetCenter().X) / (_headArea.Size.X / 2f);

		return Mathf.Clamp(side, -1f, 1f) * _swayReach;
	}

	/// <summary>Traces each animation only once.</summary>
	private Vector2[] GetOutline(StringName animation)
	{
		if (!_knownOutlines.TryGetValue(animation, out Vector2[]? outline))
		{
			outline = SpriteOutline.Trace(_frames, animation, _frameSize);
			_knownOutlines[animation] = outline;
		}

		return outline;
	}
}
