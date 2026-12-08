using UnityEngine;

internal static class ChasquiGuardianArt
{
    static readonly string[] Pixels =
    {
        "......HHHH......",
        ".....HOOOOH.....",
        "....HOOOOOOH....",
        "..HHHHHHHHHHHH..",
        ".HOOOOOOOOOOOOH.",
        "..HHHHHHHHHHHH..",
        "....HSSSSSSH....",
        "....HSKSSKSH....",
        "....HSSSSSSH....",
        "....HHSSSSHH....",
        "...HHRRRRRRHH...",
        "..HHRYYRYRYRHH..",
        "..HSRRRRRRRRSH..",
        "..HSRTTTTTTRSH..",
        "...HTTYYTTTH....",
        "...HTTTTTTTH....",
        "...HTTTTTTTH....",
        "...HTTTTTTTH....",
        "...HHHHHHHHH....",
        "....HOOHOOH.....",
        "....HHHHHHH....."
    };

    public static Sprite Create()
    {
        var texture = new Texture2D(Pixels[0].Length, Pixels.Length, TextureFormat.RGBA32, false)
        {
            name = "Sprite de la guardiana",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < Pixels.Length; y++)
        for (int x = 0; x < Pixels[y].Length; x++)
            texture.SetPixel(x, Pixels.Length - 1 - y, PixelColor(Pixels[y][x]));

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, 0f), 16);
    }

    static Color32 PixelColor(char pixel) => pixel switch
    {
        'H' => new Color32(56, 33, 33, 255),
        'O' => new Color32(153, 103, 63, 255),
        'S' => new Color32(222, 155, 105, 255),
        'K' => new Color32(34, 22, 25, 255),
        'R' => new Color32(163, 56, 64, 255),
        'Y' => new Color32(238, 188, 104, 255),
        'T' => new Color32(41, 117, 110, 255),
        _ => new Color32(0, 0, 0, 0)
    };
}
