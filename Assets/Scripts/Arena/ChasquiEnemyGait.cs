using UnityEngine;

// Update only the pose. Physics and the sprite's foot anchor stay on the root.
internal sealed class ChasquiEnemyGait
{
    readonly SpriteRenderer sprite;
    readonly bool ranged;
    readonly ChasquiSpriteSet frames;
    int facing;
    Vector2 previous;
    float stride, movingUntil;

    public ChasquiEnemyGait(SpriteRenderer sprite, Vector2 position, bool ranged, ChasquiSpriteSet frames)
    {
        this.sprite = sprite;
        this.ranged = ranged;
        this.frames = frames;
        previous = position;
        if (frames != null) sprite.sprite = frames.Pose(0, 0);
    }

    public int Step(Vector2 position, Vector2 facingDirection, bool preparing, bool attacking)
    {
        Vector2 travel = position - previous;
        previous = position;
        bool action = preparing || attacking;
        bool walking = !action && facingDirection.sqrMagnitude > .01f &&
            Vector2.Dot(travel, facingDirection) > .0001f && travel.sqrMagnitude < .25f;
        Vector2 direction = walking ? travel : facingDirection;
        if (direction.sqrMagnitude > .000025f)
            facing = StableFacing(direction, facing);

        float stepLength = ranged ? .28f : .22f;
        int contact = -1;
        if (walking)
        {
            int previousFrame = Mathf.FloorToInt(stride / stepLength);
            stride = Mathf.Repeat(stride + travel.magnitude, stepLength * 4f);
            int frame = Mathf.FloorToInt(stride / stepLength);
            if (frame != previousFrame && (frame == 0 || frame == 2)) contact = frame / 2;
            movingUntil = Time.time + .1f;
        }

        if (frames != null)
            sprite.sprite = action ? frames.Pose(facing, 3) :
                Time.time < movingUntil ? frames.Walking(facing, stride, stepLength) : frames.Pose(facing, 0);
        else if (facing == 1 || facing == 3)
            sprite.flipX = facing == 3;
        return contact;
    }

    internal void BeginEntry(Vector2 direction)
    {
        facing = StableFacing(direction, facing);
        if (frames != null) sprite.sprite = frames.Pose(facing, 0);
        else if (facing == 1 || facing == 3) sprite.flipX = facing == 3;
    }

    // Keep the current axis near diagonals instead of switching every physics tick.
    internal void StompPose(Vector2 position, Vector2 direction)
    {
        Step(position, direction, true, false);
        if (frames != null) sprite.sprite = frames.Pose(facing, 2);
    }

    internal static int StableFacing(Vector2 direction, int current)
    {
        float horizontal = Mathf.Abs(direction.x);
        float vertical = Mathf.Abs(direction.y);
        bool wasHorizontal = current == 1 || current == 3;
        bool useHorizontal = wasHorizontal ? horizontal * 1.3f >= vertical : horizontal > vertical * 1.3f;
        return useHorizontal ? (direction.x > 0 ? 1 : 3) : (direction.y > 0 ? 2 : 0);
    }
}
