using UnityEngine;

internal sealed class ChasquiPlazaArt : MonoBehaviour
{
    const float FireWidth = 1.85f, FireDepth = 1.60f;
    const float FireFade = .55f;
    Sprite paving, fire, maul;
    SpriteRenderer warning;
    bool chargingFire;
    float fireUntil;

    internal Sprite Maul => maul;

    internal void Configure(Material material, Vector2 center)
    {
        paving = MakePaving();
        var floor = MakeRenderer("Adoquines de la plaza", material, paving, -17);
        floor.transform.position = center;
        fire = MakeFire();
        warning = MakeRenderer("Grietas encendidas", material, fire, 14);
        warning.transform.localScale = new Vector3(FireWidth * 2f, FireDepth * 2f, 1f);
        warning.enabled = false;
        maul = MakeMaul();
    }

    SpriteRenderer MakeRenderer(string name, Material material, Sprite sprite, int order)
    {
        var item = new GameObject(name);
        item.transform.SetParent(transform, false);
        var art = item.AddComponent<SpriteRenderer>();
        art.sprite = sprite;
        art.sharedMaterial = material;
        art.sortingOrder = order;
        return art;
    }

    internal static bool IsInsideFire(Vector2 relative)
    {
        var normalized = new Vector2(relative.x / FireWidth, relative.y / FireDepth);
        return normalized.sqrMagnitude <= 1f;
    }

    internal void Warn(Vector2 ground)
    {
        warning.transform.position = ground;
        warning.color = Color.white;
        warning.enabled = true;
        chargingFire = true;
    }

    internal void Ignite()
    {
        chargingFire = false;
        fireUntil = Time.time + FireFade;
        warning.color = new Color(1f, .96f, .72f);
    }

    internal void CancelWarning()
    {
        if (!chargingFire) return;
        chargingFire = false;
        warning.enabled = false;
    }

    void LateUpdate()
    {
        if (warning == null || !warning.enabled) return;
        if (chargingFire)
        {
            float pulse = .86f + .14f * Mathf.Sin(Time.time * 14f);
            warning.color = new Color(1f, .86f, .65f, pulse);
            return;
        }

        float remaining = Mathf.Clamp01((fireUntil - Time.time) / FireFade);
        warning.color = new Color(1f, .95f, .74f, remaining);
        if (remaining <= 0) warning.enabled = false;
    }

    static Sprite MakePaving()
    {
        const int width = 216, height = 140;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float nx = Mathf.Abs((x + .5f) / width * 2 - 1);
            float ny = Mathf.Abs((y + .5f) / height * 2 - 1);
            float outline = Mathf.Max(nx, ny) + .41f * Mathf.Min(nx, ny);
            if (outline >= 1.09f) continue;
            int row = y / 13, stagger = row % 2 * 11;
            int localX = (x + stagger) % 22, localY = y % 13;
            int column = (x + stagger) / 22;
            float grain = ((x * 37 + y * 13 + x * y * 3) % 31) / 31f;
            float stone = ((row * 19 + column * 29 + row * column * 7) % 23) / 22f;
            float shade = .54f + stone * .13f + grain * .065f;
            if (localX < 1 || localY < 1) shade *= .77f;
            else if (localY == 11 || localX == 20) shade *= 1.13f;
            if (outline > .96f) shade *= .76f;
            float alpha = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.01f, 1.09f, outline));
            pixels[y * width + x] = new Color(shade, shade * .88f, shade * .68f, alpha);
        }
        return MakeSprite(width, height, 22, pixels);
    }

    static Sprite MakeFire()
    {
        const int size = 88;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var p = (new Vector2(x + .5f, y + .5f) / size - Vector2.one * .5f) * 2f;
            float radius = p.magnitude;
            if (radius >= 1f) continue;
            float angle = Mathf.Atan2(p.y, p.x);
            float branch = Mathf.Abs(Mathf.Sin(angle * 4 + radius * 8 + Mathf.Sin(angle * 9 + radius * 19) * .43f));
            float fade = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.88f, 1f, radius));
            Color c = new Color(.57f,.14f,.045f,.40f);
            if (branch < .11f + (1 - radius) * .10f)
                c = new Color(1f, .76f, .29f, .98f);
            else if (branch < .35f) c = new Color(.93f, .34f, .085f, .84f);
            c.a *= fade;
            pixels[y * size + x] = c;
        }
        return MakeSprite(size, size, size, pixels);
    }

    static Sprite MakeMaul()
    {
        const int size = 32;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float grip = Mathf.Abs(x - (9 + .32f * y));
            if (grip < 2.3f && y >= 2 && y <= 25)
                pixels[y * size + x] = grip < 1.25f ? new Color(.57f,.32f,.16f) : new Color(.27f,.15f,.08f);
            float stone = Mathf.Abs((x - 18f) / 10.6f) + Mathf.Abs((y - 24f) / 6.8f) * .80f;
            if (stone > 1) continue;
            Color shade = stone > .82f ? new Color(.27f,.15f,.11f) :
                y > 25 ? new Color(.72f,.44f,.28f) : new Color(.49f,.28f,.20f);
            if (x - Mathf.FloorToInt(y * .44f) == 6 || x + y == 44) shade = new Color(1f,.62f,.25f);
            pixels[y * size + x] = shade;
        }
        return MakeSprite(size, size, 29, pixels);
    }

    static Sprite MakeSprite(int width, int height, int pixelsPerUnit, Color32[] pixels)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, pixelsPerUnit);
    }

    void OnDestroy()
    {
        foreach (var sprite in new[] { paving, fire, maul })
        {
            if (sprite == null) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }
}
