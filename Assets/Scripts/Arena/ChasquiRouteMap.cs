using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

internal sealed class ChasquiRouteMap : MonoBehaviour
{
    internal static readonly Rect Bounds = Rect.MinMaxRect(-18, -12, 48, 37);
    internal static readonly Vector2 MaizeGate = new Vector2(8f, -4.85f);
    internal static readonly Vector2 ReturnGate = new Vector2(26.5f, 23.6f);
    internal static readonly Vector2[] TrailPath =
    {
        new(-5.7f, -3.9f), new(1f, -3.5f), new(7.5f, -3.5f), MaizeGate, new(9f, -5.55f),
        new(13f, -5.65f), new(18.5f, -6.75f), new(23.5f, -5f), new(32f, -5f), new(38f, -5f)
    };
    internal static readonly Vector2[] PlazaPath =
    {
        new(32f, -5f), new(37f, -3.6f), new(38f, 0f), new(38f, 5.6f),
        new(34f, 10.5f), new(34f, 22f), new(34f, 26.8f)
    };
    internal static readonly Vector2[] ReturnPath =
    {
        new(34f, 26.8f), new(28.5f, 26.8f), ReturnGate, new(24f, 20.8f), new(18f, 17.2f),
        new(10f, 15.4f), new(1f, 13.7f), new(-7.5f, 12.7f), new(-13.7f, 10.5f),
        new(-13.7f, .9f), new(-11.2f, .9f)
    };
    internal static readonly Vector2[] LanternPoints = { new(39.3f, 3f), new(37.4f, 7.8f), new(35.3f, 13f), new(32.65f, 17f), new(35.4f, 20.4f) };
    internal static readonly Vector2[] LetterPoints = { Vector2.zero, new(10.2f, -5.6f), new(38.25f, 3f) };
    readonly List<Sprite> paths = new List<Sprite>();

    internal void Configure(Material material)
    {
        var grass = GameObject.Find("Suelo_Cesped").GetComponent<Tilemap>();
        var samples = new List<TileBase>();
        for (int y = -4; y <= 4; y++)
        for (int x = -5; x <= 5; x++)
        {
            var tile = grass.GetTile(new Vector3Int(x, y, 0));
            if (tile != null && !samples.Contains(tile)) samples.Add(tile);
        }
        ExtendGrass(grass, new BoundsInt(18, -12, 0, 30, 49, 1), samples);
        ExtendGrass(grass, new BoundsInt(-18, 12, 0, 36, 25, 1), samples);

        var edges = GameObject.Find("Limites_Jugables").transform;
        Boundary(edges, "Limite_Norte", new Vector2(15, 37.2f), new Vector2(67f, .4f));
        Boundary(edges, "Limite_Sur", new Vector2(15, -12.2f), new Vector2(67f, .4f));
        Boundary(edges, "Limite_Oeste", new Vector2(-18.2f, 12.5f), new Vector2(.4f, 50f));
        Boundary(edges, "Limite_Este", new Vector2(48.2f, 12.5f), new Vector2(.4f, 50f));

        PaintPath("Camino del maizal a El Sendero", TrailPath, 1.27f, material);
        PaintPath("Camino de faroles", PlazaPath, 1.35f, material);
        PaintPath("Atajo a la Guardiana", ReturnPath, .86f, material);

        var village = GameObject.Find("Aldea_Entorno").transform;
        var trees = village.Find("Arboles").GetChild(0).gameObject;
        var rocks = village.Find("Rocas").GetChild(0).gameObject;
        var houses = village.Find("Casas");
        var thatch = houses.GetChild(0).gameObject;
        var tileRoof = houses.GetChild(1).gameObject;

        Place("Casa de la plaza", tileRoof, new Vector2(28.8f, 18.2f), .95f);
        Place("Casa del camino", thatch, new Vector2(39.2f, 18.9f), .97f);
        Place("Casa detrás de la plaza", thatch, new Vector2(41.4f, 28.4f), .86f);
        Place("Casa de El Sendero", thatch, new Vector2(25.4f, -.7f), .83f);
        Place("Roca junto a El Sendero", rocks, new Vector2(30.8f, -.75f), .87f);
        Place("Roca de cobertura sur", rocks, new Vector2(34.9f, -7.7f), .86f);
        Place("Roca del giro", rocks, new Vector2(35.1f, 4.05f), .8f);
        Place("Roca del atajo", rocks, new Vector2(23.2f, 24.9f), .88f);
        Place("Roca del atajo", rocks, new Vector2(28.7f, 22.4f), .88f);
        Place("Roca junto al camino", rocks, new Vector2(19.3f, -3f), .8f);
        var wall = ChasquiBlessingArt.Draw("4f4b3e 726553 988671 b4a68b 6f7760",
            "...3333333323333333....", "..344444444334444443...", ".15555522223333335551..",
            ".13233333333332333331..", ".13333333233333333331..", ".12222222222222222221..",
            ".13333332333333233331..", ".13333333333333333331..", ".11222222221122222211..",
            "..111111111111111111...");
        paths.Add(wall);
        LowWall(wall, material, new Vector2(13.8f, -8.25f), 4);
        LowWall(wall, material, new Vector2(19.4f, -3.5f), 3);
        LowWall(wall, material, new Vector2(31.7f, 31.2f), 4);

        Vector2[] groves =
        {
            new(17.7f, -9.6f), new(21.7f, -9.7f), new(27f, -10f), new(35.8f,-10.5f), new(43.2f, -8.4f),
            new(21.5f,-2.25f), new(18f, 1f), new(25f,3.3f), new(29.5f, 3.7f), new(32.5f, 1.45f),
            new(41f, -1f), new(44f, 0.5f), new(41.5f, 8.5f), new(45f, 11.9f), new(40f, 13.4f),
            new(29.8f, 10.1f), new(26f, 7.9f), new(22.6f, 10f), new(25f, 13.8f), new(28.2f, 15f),
            new(21.7f, 15.6f), new(16f, 12.9f), new(13.3f, 18.6f), new(8.4f, 12.1f), new(3.5f, 17.2f),
            new(-1.2f, 15.8f), new(-3.7f, 11.3f), new(-7.6f, 15.1f), new(-14.7f, 14.2f), new(-16.2f, 10.4f),
            new(23.2f, 20.5f), new(21.2f, 23.9f), new(23.4f, 27.8f), new(25.8f, 30.5f),
            new(29.3f, 33.8f), new(34.2f, 34.1f), new(38.4f, 33.7f), new(43.7f, 32.4f), new(45.9f, 24f)
        };
        for (int i = 0; i < groves.Length; i++)
            Place("Arboleda de la ruta", trees, groves[i], .83f + .12f * (i % 3));

        var flowers = GameObject.Find("Decoracion").GetComponent<Tilemap>();
        var plant = flowers.GetTile(new Vector3Int(-8, 2, 0));
        if (plant != null)
        {
            Vector2Int[] clumps = { new(20,-8), new(23,-3), new(26,-8), new(39,-6), new(36,1), new(41,7),
                new(32,11), new(36,16), new(30,22), new(40,24), new(32,31), new(26,21), new(18,19), new(5,16), new(-11,13) };
            foreach (var point in clumps) flowers.SetTile(new Vector3Int(point.x, point.y, 0), plant);
        }
    }

    static void ExtendGrass(Tilemap grass, BoundsInt area, List<TileBase> palette)
    {
        if (palette.Count == 0) return;
        var fill = new TileBase[area.size.x * area.size.y];
        for (int y = 0; y < area.size.y; y++)
        for (int x = 0; x < area.size.x; x++)
        {
            int hash = unchecked((x + area.xMin) * 73856093 ^ (y + area.yMin) * 19349663);
            fill[y * area.size.x + x] = palette[(hash & int.MaxValue) % palette.Count];
        }
        grass.SetTilesBlock(area, fill);
    }

    static void Boundary(Transform edges, string name, Vector2 position, Vector2 size)
    {
        var boundary = edges.Find(name);
        boundary.position = position;
        boundary.GetComponent<BoxCollider2D>().size = size;
    }

    void Place(string name, GameObject art, Vector2 position, float size)
    {
        var instance = Instantiate(art, position, Quaternion.identity, transform);
        instance.name = name;
        instance.transform.localScale = Vector3.one * size;
        instance.GetComponent<SpriteRenderer>().sortingOrder = 1000 - Mathf.RoundToInt(position.y * 10);
    }

    void LowWall(Sprite sprite, Material material, Vector2 start, int pieces)
    {
        const float step = 1.36f;
        var wall = new GameObject("Muro bajo de piedra");
        wall.transform.SetParent(transform, false);
        wall.transform.position = start;
        wall.layer = LayerMask.NameToLayer("Obstaculos");
        var collider = wall.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(pieces * step, .44f);
        collider.offset = new Vector2((pieces - 1) * step * .5f, 0);
        for (int i = 0; i < pieces; i++)
        {
            var segment = new GameObject("Piedras del muro");
            segment.transform.SetParent(wall.transform, false);
            segment.transform.localPosition = new Vector3(i * step, .20f, 0);
            segment.transform.localScale = Vector3.one * 1.5f;
            var renderer = segment.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 1000 - Mathf.RoundToInt(start.y * 10);
        }
    }

    void PaintPath(string name, Vector2[] points, float halfWidth, Material material)
    {
        const int pixelsPerUnit = 15;
        Vector2 minimum = points[0], maximum = points[0];
        foreach (var point in points)
        {
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }
        minimum -= Vector2.one * (halfWidth + .5f);
        maximum += Vector2.one * (halfWidth + .5f);
        int width = Mathf.CeilToInt((maximum.x - minimum.x) * pixelsPerUnit);
        int height = Mathf.CeilToInt((maximum.y - minimum.y) * pixelsPerUnit);
        var pixels = new Color32[width * height];
        for (int segment = 0; segment < points.Length - 1; segment++)
        {
            Vector2 from = (points[segment] - minimum) * pixelsPerUnit;
            Vector2 to = (points[segment + 1] - minimum) * pixelsPerUnit;
            Vector2 delta = to - from;
            float inverseLength = 1f / delta.sqrMagnitude;
            float radius = (halfWidth + .4f) * pixelsPerUnit;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.x, to.x) - radius));
            int x1 = Mathf.Min(width - 1, Mathf.CeilToInt(Mathf.Max(from.x, to.x) + radius));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.y, to.y) - radius));
            int y1 = Mathf.Min(height - 1, Mathf.CeilToInt(Mathf.Max(from.y, to.y) + radius));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 offset = new Vector2(x, y) - from;
                float along = Mathf.Clamp01(Vector2.Dot(offset, delta) * inverseLength);
                float distance = (offset - delta * along).magnitude / pixelsPerUnit;
                int grain = (x * 17 + y * 31 + x * y * 7) % 31;
                float edge = halfWidth + Mathf.Sin(x * .08f + y * .11f) * .12f + (grain - 15) * .005f;
                byte alpha = (byte)(230f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge - .30f, edge + .36f, distance))));
                int pixel = y * width + x;
                if (alpha > pixels[pixel].a)
                    pixels[pixel] = new Color32((byte)(156 + grain), (byte)(108 + grain), (byte)(55 + grain), alpha);
            }
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.zero, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        paths.Add(sprite);
        var road = new GameObject(name);
        road.transform.SetParent(transform, false);
        road.transform.position = minimum;
        var renderer = road.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.sortingOrder = -18;
    }

    void OnDestroy()
    {
        foreach (var path in paths)
        {
            Destroy(path.texture);
            Destroy(path);
        }
    }
}
