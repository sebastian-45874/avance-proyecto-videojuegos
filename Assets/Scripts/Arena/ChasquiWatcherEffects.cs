using UnityEngine;

internal sealed class ChasquiWatcherEffects : MonoBehaviour
{
    const float CrackLifetime = 4f;
    static readonly Color PaleDust = new Color(1f, .83f, .56f);
    static readonly Color DarkDust = new Color(.61f, .43f, .25f);
    static readonly Color Rock = new Color(.87f, .74f, .55f);

    sealed class Particle
    {
        internal SpriteRenderer Art;
        internal Vector2 Start, Travel;
        internal Color Tint;
        internal float Age, Life, Size, Lift, Rotation;
        internal bool IsStone;
    }

    readonly Particle[] particles = new Particle[88];
    readonly SpriteRenderer[] footmarks = new SpriteRenderer[16];
    readonly float[] footmarkExpiry = new float[16];
    int nextParticle;
    int nextFootmark;
    Sprite dust, stone, crackSprite, flame;
    SpriteRenderer crack, stompWarning;
    AudioSource impactAudio;
    AudioClip impactClip;
    ChasquiCameraFollow cameraFollow;
    float crackAge;
    internal Sprite StoneSprite => stone;

    internal void Configure(Material material, ChasquiCameraFollow camera)
    {
        cameraFollow = camera;
        dust = MakeParticle(false);
        stone = MakeParticle(true);
        flame = MakeFlame();
        for (int i = 0; i < particles.Length; i++)
        {
            var art = CreateArt("Partícula de tierra", material);
            art.enabled = false;
            particles[i] = new Particle { Art = art };
        }

        crackSprite = MakeCrack();
        crack = CreateArt("Grieta temporal del Vigía", material);
        crack.sprite = crackSprite;
        crack.sortingOrder = 12;
        crack.gameObject.SetActive(false);
        stompWarning = CreateArt("Aviso de pisotón", material);
        stompWarning.sprite = crackSprite;
        stompWarning.sortingOrder = 13;
        stompWarning.enabled = false;
        for (int i = 0; i < footmarks.Length; i++)
        {
            footmarks[i] = CreateArt("Fisura de pisada", material);
            footmarks[i].sprite = crackSprite;
            footmarks[i].sortingOrder = 11;
            footmarks[i].enabled = false;
        }

        impactClip = MakeImpactClip();
        impactAudio = gameObject.AddComponent<AudioSource>();
        impactAudio.playOnAwake = false;
        impactAudio.volume = .56f;
    }

    SpriteRenderer CreateArt(string objectName, Material material)
    {
        var item = new GameObject(objectName);
        item.transform.SetParent(transform, false);
        var art = item.AddComponent<SpriteRenderer>();
        art.sharedMaterial = material;
        return art;
    }

    internal void Telegraph(Vector2 feet, Vector2 aim)
    {
        Vector2 side = new Vector2(-aim.y, aim.x);
        for (int i = 0; i < 7; i++)
        {
            Vector2 point = feet + aim * (.28f + i * .41f) + side * (i % 2 == 0 ? .09f : -.09f);
            Emit(point, aim * .18f, PaleDust, .31f + i * .022f, .45f + i * .045f, .15f, false);
        }
    }

    internal void Trail(Vector2 feet, Vector2 aim)
    {
        Vector2 side = new Vector2(-aim.y, aim.x);
        Emit(feet - aim * .24f + side * .18f, -aim * .44f + side * .23f, PaleDust, .73f, .67f, .17f, false);
        Emit(feet - aim * .10f - side * .19f, -aim * .37f - side * .21f, DarkDust, .62f, .58f, .15f, false);
        Emit(feet, -aim * .46f + side * Random.Range(-.40f, .40f), Rock, .18f, .48f, .33f, true);
    }

    internal void StoneTrail(Vector2 point, Vector2 direction)
    {
        Emit(point - direction * .16f, -direction * .23f, PaleDust, .44f, .31f, .11f, false);
    }

    internal void ArrivalDust(Vector2 point)
    {
        for (int i = 0; i < 13; i++)
        {
            float angle = i * 2.39996f;
            Vector2 side = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (.18f + i % 4 * .135f);
            Emit(point + side * .65f, side, i % 3 == 0 ? DarkDust : PaleDust,
                .41f + i % 3 * .08f, .68f + i % 4 * .11f, .24f, false);
        }
    }

    internal void AttachFlame(Transform projectile, Material material)
    {
        var aura = CreateArt("Llamas del proyectil", material);
        aura.transform.SetParent(projectile, false);
        aura.transform.localPosition = new Vector2(0f,.28f);
        aura.transform.localScale = Vector3.one * 1.45f;
        aura.sprite = flame;
        aura.sortingOrder = 1199;
    }

    internal void EmberTrail(Vector2 point, Vector2 advance)
    {
        Emit(point - advance * .17f, -advance * .38f, Color.white, .37f,.26f,.14f, false, flame);
        Emit(point, -advance * .30f + Vector2.up * .16f, new Color(1f,.56f,.18f), .105f,.38f,.25f, true);
    }

    internal void EmberImpact(Vector2 point)
    {
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 2.39996f;
            Vector2 drift = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (.25f + .055f * i);
            bool spark = i % 3 != 0;
            Emit(point, drift, spark ? new Color(1f,.61f,.20f) : Color.white,
                spark ? .15f : .45f, .32f + i % 3 * .06f, spark ? .39f : .26f, spark, spark ? null : flame);
        }
    }

    internal void ShowStomp(Vector2 point, float radius)
    {
        stompWarning.transform.position = point;
        stompWarning.transform.localScale = Vector3.one * (radius * .61f);
        stompWarning.color = new Color(1f,.65f,.34f);
        stompWarning.enabled = true;
    }

    internal void CancelStomp() => stompWarning.enabled = false;

    internal void LandStomp(Vector2 point, float radius)
    {
        CancelStomp();
        for (int i = 0; i < 20; i++)
        {
            float angle = i * 2.39996f;
            Vector2 outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            bool chip = i % 3 == 0;
            Emit(point + outward * .26f, outward * (radius * (.60f + i % 5 * .09f)),
                chip ? Rock : PaleDust, chip ? .15f : .53f,.43f + i % 4 * .05f, chip ? .36f : .20f, chip);
        }
        impactAudio.PlayOneShot(impactClip, .86f);
        if (cameraFollow != null) cameraFollow.Shake(.26f, .12f);
    }

    internal void StoneImpact(Vector2 point)
    {
        for (int i = 0; i < 9; i++)
        {
            float angle = i * 2.39996f;
            Vector2 travel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (.26f + i * .055f);
            bool chip = i % 2 == 0;
            Emit(point, travel, chip ? Rock : PaleDust, chip ? .14f : .56f, .46f, chip ? .35f : .19f, chip);
        }
    }

    internal void FireBurst(Vector2 point)
    {
        for (int i = 0; i < 30; i++)
        {
            float angle = i * 2.39996f;
            Vector2 drift = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 basePoint = point + drift * (.28f + i % 6 * .237f);
            bool ember = i % 3 != 0;
            Color tint = ember ? Color.Lerp(new Color(1f,.23f,.045f), new Color(1f,.89f,.33f), i % 5 / 4f) :
                new Color(.82f,.30f,.10f);
            Emit(basePoint, drift * .42f, tint, ember ? .24f : .66f,
                .47f + (i % 5) * .08f, ember ? .76f : .42f, ember);
        }
        if (cameraFollow != null) cameraFollow.Shake(.21f, .07f);
    }

    internal void SpearImpact(Vector2 point, bool rocky)
    {
        for (int i = 0; i < (rocky ? 7 : 5); i++)
        {
            float angle = i * 2.39996f;
            Vector2 drift = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (.20f + i * .043f);
            bool chip = rocky && i % 2 == 0;
            Color color = i == 0 ? new Color(1f,.96f,.71f) : chip ? Rock : PaleDust;
            Emit(point, drift, color, chip ? .17f : .27f, .23f + i % 3 * .035f, chip ? .27f : .12f, chip);
        }
    }

    internal void Steam(Vector2 bowl)
    {
        for (int i = 0; i < 10; i++)
        {
            float side = Mathf.Sin(i * 2.39996f);
            Vector2 origin = bowl + new Vector2(side * i * .009f, i * .027f);
            Emit(origin, new Vector2(side * .21f, .09f), new Color(1f,.94f,.78f),
                .28f + i % 3 * .055f, .52f + i * .047f, .46f + i * .034f, false);
        }
    }

    internal void BossFootstep(Vector2 feet, Vector2 advance, int foot, int type)
    {
        Vector2 cross = new Vector2(-advance.y, advance.x);
        Vector2 ground = feet + cross * (foot == 0 ? .15f : -.15f) - advance * .06f;
        int slot = nextFootmark;
        nextFootmark = (slot + 1) % footmarks.Length;
        var mark = footmarks[slot];
        mark.transform.position = ground;
        float angle = Mathf.Atan2(cross.y, cross.x) * Mathf.Rad2Deg + (foot == 0 ? 12f : -15f);
        mark.transform.rotation = Quaternion.Euler(0, 0, angle);
        mark.transform.localScale = type == 1 ? new Vector3(.14f,.105f,1f) : new Vector3(.21f,.15f,1f);
        footmarkExpiry[slot] = Time.time + 1.4f;
        mark.color = Color.white;
        mark.enabled = true;

        Emit(ground, -advance * .18f, PaleDust, type == 1 ? .22f : .32f, .34f, .12f, false);
        if (type == 1) return;
        Color chip = type == 2 ? new Color(1f,.54f,.18f) : Rock;
        int count = type == 2 ? 1 : 2;
        for (int i = 0; i < count; i++)
            Emit(ground, cross * (i == 0 ? .18f : -.18f), chip, .11f, .36f, .17f, true);
    }

    internal void LeafTrail(Vector2 feet, Vector2 advance, Sprite leaf)
    {
        Vector2 side = new Vector2(-advance.y, advance.x);
        for (int i = 0; i < 2; i++)
        {
            float offset = i == 0 ? -.14f : .14f;
            Emit(feet + side * offset, -advance * .36f + side * offset, Color.white,
                .53f, .52f + .1f * i, .17f, true, leaf);
        }
    }

    internal void ClayTrail(Vector2 point, Vector2 advance)
    {
        Emit(point, -advance * .23f, new Color(.99f,.64f,.39f), .31f, .23f,.10f, false);
    }

    internal void Impact(Vector2 ground, Vector2 incoming)
    {
        crack.transform.position = ground;
        crack.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(incoming.y, incoming.x) * Mathf.Rad2Deg);
        crack.color = Color.white;
        crackAge = 0;
        crack.gameObject.SetActive(true);

        Vector2 side = new Vector2(-incoming.y, incoming.x);
        for (int i = 0; i < 30; i++)
        {
            bool chip = i < 16;
            Vector2 travel = -incoming * Random.Range(.42f, 1.52f) + side * Random.Range(-1.24f, 1.24f);
            Emit(ground, travel, chip ? Rock : Color.Lerp(DarkDust, PaleDust, Random.value),
                chip ? Random.Range(.17f, .30f) : Random.Range(.58f, .89f),
                Random.Range(.50f, .81f), chip ? Random.Range(.45f, .96f) : .27f, chip);
        }
        impactAudio.PlayOneShot(impactClip);
        if (cameraFollow != null) cameraFollow.Shake(.23f, .11f);
    }

    void Emit(Vector2 start, Vector2 travel, Color tint, float size, float life, float lift, bool isStone,
        Sprite shape = null)
    {
        var particle = particles[nextParticle];
        nextParticle = (nextParticle + 1) % particles.Length;
        particle.Start = start;
        particle.Travel = travel;
        particle.Tint = tint;
        particle.Size = size;
        particle.Life = life;
        particle.Lift = lift;
        particle.IsStone = isStone;
        particle.Rotation = Random.Range(0f, 360f);
        particle.Age = 0;
        particle.Art.sprite = shape != null ? shape : isStone ? stone : dust;
        particle.Art.sortingOrder = 1004 - Mathf.RoundToInt(start.y * 10f);
        particle.Art.transform.position = start;
        particle.Art.transform.localScale = Vector3.one * size;
        particle.Art.color = tint;
        particle.Art.enabled = true;
    }

    void LateUpdate()
    {
        foreach (var p in particles)
        {
            if (p == null || !p.Art.enabled) continue;
            p.Age += Time.deltaTime;
            float t = Mathf.Clamp01(p.Age / p.Life);
            if (t >= 1)
            {
                p.Art.enabled = false;
                continue;
            }

            float distance = t * (2f - t);
            p.Art.transform.position = p.Start + p.Travel * distance + Vector2.up *
                (p.IsStone ? 4f * p.Lift * t * (1f - t) : p.Lift * t);
            p.Art.transform.localScale = Vector3.one * (p.Size * (p.IsStone ? 1f : .55f + 1.07f * t));
            p.Art.transform.rotation = Quaternion.Euler(0, 0, p.Art.sprite == flame ? p.Rotation % 28f - 14f :
                p.Rotation + (p.IsStone ? t * 170f : 0));
            var color = p.Tint;
            color.a = (p.IsStone ? 1f : .83f) * (1f - t * t);
            p.Art.color = color;
        }

        for (int i = 0; i < footmarks.Length; i++)
        {
            var mark = footmarks[i];
            if (mark == null || !mark.enabled) continue;
            float remaining = footmarkExpiry[i] - Time.time;
            mark.enabled = remaining > 0;
            mark.color = new Color(1f,1f,1f,.86f * Mathf.Clamp01(remaining / .65f));
        }

        if (stompWarning != null && stompWarning.enabled)
            stompWarning.color = new Color(1f,.65f,.34f,.88f + Mathf.Sin(Time.time * 21f) * .12f);
        if (crack == null || !crack.gameObject.activeSelf) return;
        crackAge += Time.deltaTime;
        crack.color = new Color(1, 1, 1, 1 - Mathf.InverseLerp(2.25f, CrackLifetime, crackAge));
        if (crackAge >= CrackLifetime) crack.gameObject.SetActive(false);
    }

    static Sprite MakeParticle(bool isStone)
    {
        const int size = 24;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var colors = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var p = new Vector2((x + .5f) / size * 2 - 1, (y + .5f) / size * 2 - 1);
            float grain = ((x * 37 + y * 67 + x * y * 13) % 31) / 30f;
            if (isStone)
            {
                float edge = Mathf.Max(Mathf.Abs(p.x + p.y * .26f), Mathf.Abs(p.y) * 1.23f) + Mathf.Abs(p.x - p.y) * .16f;
                if (edge > .94f) continue;
                float tone = edge > .76f ? .49f : Mathf.Clamp01(.74f + p.y * .29f + grain * .13f);
                colors[y * size + x] = new Color(tone, tone, tone, 1);
            }
            else
            {
                float radius = Mathf.Min((p - new Vector2(-.25f, -.08f)).magnitude,
                    (p - new Vector2(.26f, .17f)).magnitude * 1.13f);
                float alpha = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .73f, radius + .13f * grain));
                float tone = .78f + grain * .22f;
                colors[y * size + x] = new Color(tone, tone, tone, alpha);
            }
        }
        texture.SetPixels(colors);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size);
    }

    static Sprite MakeFlame()
    {
        const int size = 24;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var colors = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float rise = y / (float)(size - 1);
            float width = (9f - 8.5f * rise) * Mathf.SmoothStep(.18f, 1f, Mathf.Clamp01(rise * 6f));
            float center = 11.5f + Mathf.Sin(rise * 5.4f) * rise * 5f;
            float edge = Mathf.Abs(x - center) / width;
            if (edge >= 1f) continue;
            colors[y * size + x] = edge < .43f && rise < .67f ? new Color(1f,.94f,.43f,1f) :
                edge < .79f ? new Color(1f,.51f,.09f,.94f) : new Color(.85f,.20f,.045f,.82f);
        }
        texture.SetPixels32(colors);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size);
    }

    static Sprite MakeCrack()
    {
        const int width = 96, height = 52;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var colors = new Color[width * height];
        Vector2[][] branches =
        {
            new Vector2[] { new(5,27), new(17,29), new(28,21), new(38,26), new(49,24), new(61,30), new(73,27), new(87,32), new(93,28) },
            new Vector2[] { new(28,21), new(24,14), new(15,9), new(12,4) },
            new Vector2[] { new(38,26), new(41,35), new(34,40), new(37,48) },
            new Vector2[] { new(49,24), new(56,16), new(65,13), new(68,5) },
            new Vector2[] { new(61,30), new(68,37), new(79,40), new(81,47) },
            new Vector2[] { new(73,27), new(79,22), new(88,20) }
        };
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var point = new Vector2(x, y);
            float distance = float.PositiveInfinity;
            foreach (var branch in branches)
            for (int i = 1; i < branch.Length; i++)
            {
                Vector2 span = branch[i] - branch[i - 1];
                float along = Mathf.Clamp01(Vector2.Dot(point - branch[i - 1], span) / span.sqrMagnitude);
                distance = Mathf.Min(distance, (point - branch[i - 1] - span * along).sqrMagnitude);
            }
            float taper = Mathf.Clamp01(1f - Mathf.Abs(x - 49f) / 49f);
            float core = .45f + taper * 2.05f;
            if (distance < core * core) colors[y * width + x] = new Color(.145f, .083f, .045f, .98f);
            else if (distance < (core + 1.6f) * (core + 1.6f))
                colors[y * width + x] = new Color(.77f, .55f, .31f, .84f);
        }
        texture.SetPixels(colors);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, 39);
    }

    static AudioClip MakeImpactClip()
    {
        const int sampleRate = 22050;
        var samples = new float[Mathf.RoundToInt(sampleRate * .29f)];
        var random = new System.Random(416);
        float smooth = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)sampleRate;
            float noise = (float)(random.NextDouble() * 2 - 1);
            smooth += (noise - smooth) * .18f;
            float thud = Mathf.Sin(Mathf.PI * 2 * (102f * t - 83f * t * t)) * Mathf.Exp(-t * 24f);
            float chips = (noise - smooth) * Mathf.Exp(-t * 69f);
            float falling = smooth * Mathf.Exp(-t * 17f) * (1 + Mathf.Sin(t * 185f));
            samples[i] = (.53f * thud + .37f * chips + .25f * falling) *
                Mathf.Clamp01(t * 850f) * Mathf.Clamp01((.29f - t) * 80f);
        }
        var clip = AudioClip.Create("Golpe seco de roca", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void OnDestroy()
    {
        foreach (var sprite in new[] { dust, stone, crackSprite, flame })
        {
            if (sprite == null) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
        if (impactClip != null) Destroy(impactClip);
    }
}
