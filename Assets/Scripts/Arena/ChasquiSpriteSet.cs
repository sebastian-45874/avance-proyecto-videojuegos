using System;
using UnityEngine;

internal sealed class ChasquiSpriteSet
{
    static readonly int[] Walk = { 1, 0, 2, 0 };
    readonly Sprite[] frames;
    readonly int columns;

    ChasquiSpriteSet(Sprite[] frames, int columns)
    {
        this.frames = frames;
        this.columns = columns;
    }

    public static ChasquiSpriteSet Load(string name, int columns = 4)
    {
        var frames = new Sprite[columns * columns];
        string prefix = name + "_";
        foreach (Sprite sprite in Resources.LoadAll<Sprite>("ChasquiSprites/" + name))
        {
            if (!sprite.name.StartsWith(prefix, StringComparison.Ordinal) ||
                sprite.name.Length != prefix.Length + 3) continue;

            int row = sprite.name[prefix.Length] - '0';
            int column = sprite.name[prefix.Length + 2] - '0';
            if (row >= 0 && row < columns && column >= 0 && column < columns)
                frames[row * columns + column] = sprite;
        }

        return Array.Exists(frames, frame => frame == null) ? null : new ChasquiSpriteSet(frames, columns);
    }

    public Sprite Pose(int direction, int pose) => frames[direction * columns + pose];

    public Sprite Walking(int direction, float distance, float stepLength) =>
        Pose(direction, Walk[Mathf.FloorToInt(distance / stepLength) % Walk.Length]);

    public static int Facing(Vector2 direction) =>
        Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
            ? (direction.x > 0 ? 1 : 3)
            : (direction.y > 0 ? 2 : 0);
}
