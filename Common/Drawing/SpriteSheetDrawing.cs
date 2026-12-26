using System.Collections.Generic;
using CompanionApp.Common.Utilities;
using Godot;

namespace CompanionApp.Common.Drawing;

/// <summary>Plays sprite sheets. The pupils and the lean during petting are the only parts that move live.</summary>
public partial class SpriteSheetDrawing : CompanionDrawing
{
	private readonly Dictionary<StringName, Vector2[]> _knownOutlines = [];
	private readonly SpriteSheetArt _art;
	private readonly Vector2I _size;

	private readonly Node2D _figure = new();
	private readonly AnimatedSprite2D _body = new();

	/// <summary>Drawn on top of the body. Only visible for animations that have pupils.</summary>
	private readonly AnimatedSprite2D _pupils = new();

	private float _sway;
	private bool _isPetted;

	public SpriteSheetDrawing(SpriteSheetArt art)
	{
		_art = art;
		_size = art.GetSize();

		foreach (AnimatedSprite2D sprite in (AnimatedSprite2D[])[_body, _pupils])
		{
			// Sprites are drawn around their center.
			sprite.Position = (Vector2)_size / 2f;
			sprite.SpriteFrames = art.Frames;
			_figure.AddChild(sprite);
		}

		_body.FrameChanged += MatchPupilsToBody;
		AddChild(_figure);
	}

	public override bool IsPetted
	{
		get => _isPetted;
		set
		{
			_isPetted = value;
			UpdateProcessing();
			ShowOutline();
		}
	}

	private bool IsUpright => !_isPetted && _sway == 0f;

	public override void _Ready()
	{
		UpdateProcessing();
	}

	/// <summary>Only runs while the pupils or the head can move.</summary>
	public override void _Process(double delta)
	{
		if (_pupils.Visible)
		{
			MovePupils((float)delta);
		}

		if (!IsUpright)
		{
			MoveHead((float)delta);
		}
	}

	public override bool Has(StringName animation)
	{
		return _art.HasPictures(animation);
	}

	public override void Play(StringName animation)
	{
		if (_body.IsPlaying() && _body.Animation == animation)
		{
			return;
		}

		ShowPupilsFor(animation);
		_body.Play(animation);
		MatchPupilsToBody();

		ShowOutline();
	}

	private void MovePupils(float delta)
	{
		Vector2 target = (FindLook((Vector2)_size / 2f) * _art.PupilReach).Round();

		// Nothing is redrawn while the pupils are already in place.
		if (_pupils.Offset != target)
		{
			_pupils.Offset = _pupils.Offset.MoveToward(target, _art.PupilSpeed * delta);
		}
	}

	private void MoveHead(float delta)
	{
		float target = _isPetted ? FindPettingSide() * _art.HeadSway : 0f;
		float sway = Mathf.Lerp(_sway, target, 1f - Mathf.Exp(-_art.SwaySpeed * delta));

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
		_figure.Transform = CreateLean(_sway);

		if (IsUpright)
		{
			UpdateProcessing();
			ShowOutline();
		}
	}

	/// <summary>Leans the art sideways. The feet stay in place and the head moves the most.</summary>
	/// <param name="sway">How far the top moves, in the art's pixels.</param>
	private Transform2D CreateLean(float sway)
	{
		return new Transform2D(Vector2.Right, new Vector2(-sway / _size.Y, 1f), new Vector2(sway, 0f));
	}

	private void ShowOutline()
	{
		if (!_body.IsPlaying())
		{
			return;
		}

		Vector2[] outline = GetOutline(_body.Animation);

		if (!IsUpright)
		{
			// Windows does not draw anything outside the outline, so it must cover the whole sway.
			Vector2[] leftmost = CreateLean(-_art.HeadSway) * outline;
			Vector2[] rightmost = CreateLean(_art.HeadSway) * outline;
			outline = Geometry2D.ConvexHull([.. leftmost, .. rightmost]);
		}

		AnnounceOutline(outline);
	}

	private void UpdateProcessing()
	{
		SetProcess(_pupils.Visible || !IsUpright);
	}

	private void ShowPupilsFor(StringName animation)
	{
		StringName pupilAnimation = animation + SpriteSheetArt.PupilsSuffix;
		bool hasPupils = _art.Frames.HasAnimation(pupilAnimation);

		if (hasPupils)
		{
			_pupils.Animation = pupilAnimation;
		}

		_pupils.Visible = hasPupils;
		_pupils.Offset = Vector2.Zero;
		UpdateProcessing();
	}

	private void MatchPupilsToBody()
	{
		if (_pupils.Visible)
		{
			_pupils.Frame = _body.Frame;
		}
	}

	/// <summary>Traces each animation only once.</summary>
	private Vector2[] GetOutline(StringName animation)
	{
		if (!_knownOutlines.TryGetValue(animation, out Vector2[]? outline))
		{
			outline = SpriteOutline.Trace(_art.Frames, animation, _size);
			_knownOutlines[animation] = outline;
		}

		return outline;
	}
}
