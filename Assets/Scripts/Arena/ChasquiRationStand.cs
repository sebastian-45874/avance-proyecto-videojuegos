using UnityEngine;

internal sealed class ChasquiRationStand : MonoBehaviour
{
    internal const int Price = 15;
    internal bool Sold { get; private set; }
    internal Vector2 BowlPosition => (Vector2)transform.position + new Vector2(.27f, .41f);
    SpriteRenderer art;
    float soldAt;

    internal void Sell()
    {
        Sold = true;
        soldAt = Time.time;
        art = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (!Sold) return;
        float alpha = 1f - Mathf.InverseLerp(.23f, 1.05f, Time.time - soldAt);
        art.color = new Color(1f, 1f, 1f, alpha);
        if (alpha <= 0) gameObject.SetActive(false);
    }

    internal static Sprite MakeSprite()
    {
        const int width = 62, height = 58;
        var art = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color32[width * height];
        Color32 wood = new Color32(98, 59, 36, 255);
        Color32 woodLight = new Color32(167, 108, 62, 255);
        Color32 ink = new Color32(64, 39, 31, 255);
        Color32 red = new Color32(167, 65, 45, 255);
        Color32 lightRed = new Color32(195, 82, 52, 255);
        Color32 teal = new Color32(53, 113, 106, 255);
        Color32 gold = new Color32(245, 198, 109, 255);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Color32 c = default;
            if (y >= 1 && y <= 7 && Mathf.Pow((x - 31f) / 29f, 2) + Mathf.Pow((y - 4f) / 4f, 2) < 1)
                c = new Color32(40, 38, 22, 72);
            bool posts = x >= 8 && x <= 11 || x >= 50 && x <= 53;
            if (posts && y >= 6 && y <= 43) c = x % 3 == 0 ? woodLight : wood;
            if (x >= 8 && x <= 53 && y >= 7 && y <= 21)
                c = y == 7 || x == 8 || x == 53 ? ink : (x % 8 == 0 ? wood : woodLight);
            if (x >= 5 && x <= 56 && y >= 20 && y <= 25) c = y <= 21 ? ink : woodLight;
            if (x >= 14 && x <= 34 && y >= 8 && y <= 20)
                c = x == 14 || x == 34 ? ink :
                    (Mathf.Abs(x - 24) + Mathf.Abs(y - 14) == 5 || y == 10 ? gold : teal);
            if (x >= 36 && x <= 51 && y >= 24 && y <= 31)
            {
                int rim = y < 27 ? 3 : 0;
                if (x >= 36 + rim && x <= 51 - rim) c = y == 31 ? gold : y == 30 ? wood : lightRed;
            }
            if (x >= 14 && x <= 24 && y >= 25 && y <= 33)
                c = x == 14 || x == 24 ? ink : (y == 33 ? gold : teal);

            int inset = Mathf.Max(0, y - 45) * 2;
            if (y >= 37 && y <= 55 && x >= 2 + inset && x < 60 - inset)
            {
                bool seam = x == 2 + inset || x == 59 - inset || y == 37;
                c = seam ? ink : y == 39 || y == 43 || (y >= 45 && (x + y) % 12 == 0) ?
                    gold : ((x / 5) % 2 == 0 ? red : lightRed);
            }
            pixels[y * width + x] = c;
        }
        art.SetPixels32(pixels);
        art.Apply();
        return Sprite.Create(art, new Rect(0, 0, width, height), new Vector2(.5f,.10f), 33);
    }
}
