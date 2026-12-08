using UnityEngine;

internal sealed class ChasquiBlessingArt : MonoBehaviour
{
    readonly Sprite[] crownViews = new Sprite[4];
    Sprite leaf, jar, handSprite, glintSprite;
    SpriteRenderer actor, crown, vase, offering, hand, glint;
    ChasquiMovement movement;
    ChasquiWatcherEffects effects;
    bool hasLeaf, hasVase, hasCrown, pendingVaseTrail;
    float gestureAt = float.NegativeInfinity, nextLeaf, cooldownUntil, gleamUntil;
    int gesture;

    internal void Configure(ChasquiMovement source, Material material, ChasquiWatcherEffects world)
    {
        movement = source;
        actor = source.GetComponent<SpriteRenderer>();
        effects = world;
        const string gold = "733e21 c47c27 f7bd48 ffe899 fff6d1";
        crownViews[0] = Draw(gold, "............", "....44......", ".4..344..4..", ".34.333.43..", ".233323233..",
            ".233333332..", "..3242423...", "..2333332...", "..1111111...");
        crownViews[1] = Draw(gold, ".........", "...44....", ".4.344.4.", ".3433334.", ".2333332.",
            "..234232.", "..233332.", "..111111.");
        crownViews[2] = Draw(gold, "............", "....33......", ".3..333..3..", ".23.333.32..", ".223333322..",
            ".233333332..", "..2344432...", "..2333332...", "..1111111...");
        crownViews[3] = crownViews[1];
        leaf = Draw("275030 4c8739 80bc52 c9e686", ".....33", "....343", "..34442", ".34442.", "24442..", "2322...", "21.....", "1......");
        jar = Draw("613b29 9f553a d58456 f1b777 ffdda0", "..12221..", "..14441..", "...232...", "..22222..", ".2333321.",
            ".3454431.", ".2333321.", ".2333321.", "..22221..", "...111...");
        handSprite = Draw("8e432b c67b50 efaa72 f4bf8f", "...33.", "..3443", ".34432", "234432", "234321", ".2221.");
        glintSprite = Draw("d78225 f5bb46 ffe595 fffbe0", "....3....", "....3....", "....4....", "...344...",
            "234444432", "...443...", "....4....", "....3....", "....3....");

        crown = Accessory("Corona del Inti puesta", material);
        vase = Accessory("Vasija al costado", material);
        vase.sprite = jar;
        offering = Accessory("Bendición en la mano", material);
        hand = Accessory("Gesto de bendición", material);
        hand.sprite = handSprite;
        glint = Accessory("Destello de la corona", material);
        glint.sprite = glintSprite;
    }

    SpriteRenderer Accessory(string label, Material material)
    {
        var root = new GameObject(label);
        root.transform.SetParent(transform, false);
        var art = root.AddComponent<SpriteRenderer>();
        art.sharedMaterial = material;
        art.enabled = false;
        return art;
    }

    internal void Show(int index)
    {
        gestureAt = Time.time;
        gesture = index;
        if (index == 0) hasLeaf = true;
        if (index == 1)
        {
            hasVase = true;
            pendingVaseTrail = true;
        }
        if (index == 2)
        {
            hasCrown = true;
            cooldownUntil = 0;
            gleamUntil = Time.time + 1.23f;
        }
    }

    internal void Cooldown(float until) => cooldownUntil = until;

    internal bool ConsumeVaseTrail()
    {
        bool pending = pendingVaseTrail;
        pendingVaseTrail = false;
        return pending;
    }

    void LateUpdate()
    {
        if (actor == null || actor.sprite == null) return;
        float now = Time.time;
        if (cooldownUntil > 0 && now >= cooldownUntil)
        {
            cooldownUntil = 0;
            gleamUntil = now + .46f;
        }

        int face = movement.DisplayedFacing;
        bool backwards = face == 2;
        float side = face == 3 || backwards ? -1 : 1;
        Bounds bounds = actor.sprite.bounds;
        float headX = Mathf.Clamp(bounds.center.x, -.09f, .09f);
        float top = bounds.max.y;
        float swing = movement.IsWalking ? Mathf.Sin(movement.WalkCycle * 2f * Mathf.PI) : 0f;
        float progress = now - gestureAt;
        Vector2 head = new Vector2(headX, top - .025f);
        Vector2 hip = new Vector2(side * .29f, top * .43f + swing * .034f);
        int sorting = actor.sortingOrder;
        bool crowning = gesture == 2 && progress < .77f;
        bool presentingJar = gesture == 1 && progress < .72f;

        crown.sprite = crownViews[face];
        Fit(crown, head, face % 2 == 0 ? .52f : .41f, sorting + 2, hasCrown && !crowning);
        crown.flipX = face == 3;
        Fit(vase, hip, .27f, sorting + (backwards ? -1 : 1), hasVase && !presentingJar);
        vase.transform.localRotation = Quaternion.Euler(0, 0, swing * 12f);
        float gleam = Mathf.Clamp01((gleamUntil - now) / .46f);
        Fit(glint, head + new Vector2(.17f * side,.16f), .30f + .16f * gleam, sorting + 5,
            crown.enabled && gleam > 0);
        glint.color = new Color(1, 1, 1, gleam);

        bool animate = progress < (gesture == 0 ? .63f : gesture == 1 ? .72f : .77f);
        offering.enabled = hand.enabled = animate;
        if (animate)
        {
            Vector2 origin = new Vector2(side * .35f, top * .50f);
            Vector2 mouth = new Vector2(headX + (face == 1 || face == 3 ? side * .19f : .04f), top * .75f);
            Vector2 end = gesture == 0 ? mouth : gesture == 1 ? hip : head;
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.05f, gesture == 0 ? .47f : .72f, progress));
            float arc = Mathf.Sin(t * Mathf.PI) * (gesture == 2 ? .35f : .23f);
            Vector2 item = Vector2.Lerp(origin, end, t) + Vector2.up * arc;
            offering.sprite = gesture == 0 ? leaf : gesture == 1 ? jar : crownViews[face];
            float size = gesture == 0 ? Mathf.Lerp(.31f, .15f, Mathf.InverseLerp(.48f,.63f,progress)) :
                gesture == 1 ? .36f : .46f;
            Fit(offering, item, size, sorting + 4, true);
            offering.flipX = face == 3 && gesture != 1;
            Fit(hand, item + new Vector2(side * .06f, -.11f), .22f, sorting + 3, true);
            hand.flipX = face == 3;
        }

        if (hasLeaf && movement.IsWalking && now >= nextLeaf && Time.deltaTime > 0)
        {
            Vector2 direction = face == 0 ? Vector2.down : face == 1 ? Vector2.right :
                face == 2 ? Vector2.up : Vector2.left;
            effects.LeafTrail((Vector2)transform.position - direction * .25f, direction, leaf);
            nextLeaf = now + .18f;
        }
    }

    static void Fit(SpriteRenderer art, Vector2 position, float width, int sorting, bool visible)
    {
        art.enabled = visible;
        if (!visible) return;
        art.sortingOrder = sorting;
        art.transform.localPosition = position;
        art.transform.localScale = Vector3.one * (width / art.sprite.bounds.size.x);
    }

    internal static Sprite Draw(string palette, params string[] rows)
    {
        int width = rows[0].Length, height = rows.Length;
        string[] entries = palette.Split(' ');
        var colors = new Color32[entries.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            ColorUtility.TryParseHtmlString("#" + entries[i], out Color color);
            colors[i] = color;
        }
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            char ink = rows[height - 1 - y][x];
            if (ink != '.') pixels[y * width + x] = colors[ink - '1'];
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, 24);
    }

    void OnDestroy()
    {
        foreach (var sprite in new[] { crownViews[0], crownViews[1], crownViews[2], leaf, jar, handSprite, glintSprite })
        {
            if (sprite == null) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }
}
