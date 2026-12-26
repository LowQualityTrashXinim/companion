shader_type canvas_item;

// Moves the corner points of a part's mesh. All of this runs on the graphics card.
// Positions are in the part's own pixels, counted from its pivot.
// PuppetPart.Deform does the same in C# to find the outline. Change both together.

uniform vec2 turn;                    // where the head points: -1 to 1
uniform float depth;                  // how far the part sticks out, in pixels
uniform vec2 round_center;            // the middle of the head
uniform vec2 round_size = vec2(1.0);  // the head's half width and half height

uniform float bend;                   // how far the loose end is moved sideways
uniform float bend_length = 1.0;      // from the pivot to the loose end, negative is up

uniform float openness = 1.0;         // for eyes: 1 is open, 0 is closed

void vertex() {
	float looseness = clamp(VERTEX.y / bend_length, 0.0, 1.0);
	VERTEX.x += bend * looseness * looseness;

	VERTEX.y *= openness;

	// The middle of a round head moves more than its edges. That makes it look three-dimensional.
	vec2 from_center = (VERTEX - round_center) / round_size;
	VERTEX += turn * depth * max(0.0, 1.0 - 0.5 * dot(from_center, from_center));
}
