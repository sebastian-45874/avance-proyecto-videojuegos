using UnityEngine;

// Small world-space sparks drawn with the same material as the arena sprites.
internal sealed class ChasquiSparks : MonoBehaviour
{
    SpriteRenderer[] particles;
    float startedAt, width, rise, duration, sizeMultiplier;
    bool unscaledBurst;
    internal Color Tint { get; set; }

    internal void Configure(Sprite sprite, Material material, Color tint, float width, float rise, float duration, float scale,
        bool unscaledBurst = false)
    {
        Tint = tint;
        this.unscaledBurst = unscaledBurst;
        startedAt = Clock;
        this.width = width;
        this.rise = rise;
        this.duration = duration;
        sizeMultiplier = scale;
        particles = new SpriteRenderer[duration > 0 ? (scale > 1 ? 22 : 14) : (scale > 1 ? 12 : 8)];
        for (int i = 0; i < particles.Length; i++)
        {
            var spark = new GameObject("Partícula");
            spark.transform.SetParent(transform, false);
            var renderer = spark.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 1250;
            particles[i] = renderer;
        }
    }

    float Clock => unscaledBurst ? Time.unscaledTime : Time.time;

    void OnEnable() => startedAt = Clock;

    void LateUpdate()
    {
        if (particles == null) return;
        float elapsed = Clock - startedAt;
        if (unscaledBurst && elapsed >= duration)
        {
            Destroy(gameObject);
            return;
        }
        bool burst = duration > 0;
        for (int i = 0; i < particles.Length; i++)
        {
            float progress = burst ? Mathf.Clamp01(elapsed / duration) : Mathf.Repeat(elapsed * .78f + i * .618f, 1f);
            Vector2 offset;
            if (burst)
            {
                float angle = i * 2.39996f;
                float distance = width * (.35f + (i % 4) * .16f) * (1f - (1f - progress) * (1f - progress));
                offset = new Vector2(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance * .7f);
            }
            else
            {
                float x = Mathf.Sin(i * 2.39996f + progress * 2f) * width * (.25f + (i % 4) * .18f);
                offset = new Vector2(x, progress * rise);
            }

            var particle = particles[i];
            particle.transform.localPosition = offset;
            float size = (.09f + (i % 3) * .038f) * sizeMultiplier;
            particle.transform.localScale = Vector3.one * size * (burst ? 1f - progress * .55f : 1f);
            Color color = Color.Lerp(Tint, Color.white, (i % 3) * .17f);
            color.a = Tint.a * (burst ? 1f - progress : Mathf.Sin(progress * Mathf.PI));
            particle.color = color;
        }
    }
}
