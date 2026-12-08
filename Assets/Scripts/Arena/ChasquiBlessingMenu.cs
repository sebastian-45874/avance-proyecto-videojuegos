using UnityEngine;

internal sealed class ChasquiBlessingMenu
{
    const float Width = 684f;
    const float Height = 270f;
    static readonly Color Cream = new Color32(248, 234, 195, 255);
    static readonly Color MutedCream = new Color32(216, 209, 174, 255);
    static readonly string[] Titles = { "Hoja de coca", "Vasija", "Corona del Inti" };
    static readonly string[] Details =
    {
        "+15% de velocidad\nMáximo +75%",
        "Dos lanzas por ataque\nRecupera una vida",
        "Aura y poder con clic\nDaño en área cada 15 s"
    };

    readonly Texture2D[] icons =
    {
        Resources.Load<Texture2D>("ChasquiBendiciones/Hoja"),
        Resources.Load<Texture2D>("ChasquiBendiciones/Vasija"),
        Resources.Load<Texture2D>("ChasquiBendiciones/Corona")
    };
    readonly GUIStyle heading = Label(29, FontStyle.Bold, Cream);
    readonly GUIStyle subtitle = Label(18, FontStyle.Normal, MutedCream);
    readonly GUIStyle cardTitle = Label(21, FontStyle.Bold, Cream);
    readonly GUIStyle benefits = Label(16, FontStyle.Normal, Cream);
    readonly GUIStyle highlightedTitle = Label(21, FontStyle.Bold, ChasquiHudStyle.HighlightInk);
    readonly GUIStyle highlightedBenefits = Label(16, FontStyle.Normal, ChasquiHudStyle.HighlightInk);

    internal int Draw(string context, ChasquiHudStyle hud)
    {
        var previousMatrix = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        var origin = new Vector3((Screen.width - Width * scale) * .5f,
            (Screen.height - Height * scale) * .5f, 0f);
        GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1f));

        hud.BlessingFrame(new Rect(0, 0, Width, Height), true);
        GUI.Label(new Rect(16, 8, Width - 32, 39), "Elige una bendición", heading);
        GUI.Label(new Rect(16, 47, Width - 32, 28), context, subtitle);

        int selected = -1;
        for (int i = 0; i < Titles.Length; i++)
        {
            var card = new Rect(21 + i * 218, 87, 206, 160);
            if (DrawCard(card, i, hud))
                selected = i;
        }

        GUI.matrix = previousMatrix;
        return selected;
    }

    bool DrawCard(Rect card, int index, ChasquiHudStyle hud)
    {
        string control = Titles[index];
        GUI.SetNextControlName(control);
        bool clicked = GUI.Button(card, GUIContent.none, GUIStyle.none);

        bool highlighted = card.Contains(Event.current.mousePosition) || GUI.GetNameOfFocusedControl() == control;
        hud.BlessingFrame(card, false, highlighted);
        if (icons[index] != null)
        {
            var icon = new Rect(card.center.x - 48, card.y + 9, 96, 61);
            GUI.DrawTexture(icon, icons[index], ScaleMode.ScaleToFit, true);
        }
        GUI.Label(new Rect(card.x + 5, card.y + 72, card.width - 10, 28), control,
            highlighted ? highlightedTitle : cardTitle);
        GUI.Label(new Rect(card.x + 5, card.y + 105, card.width - 10, 43), Details[index],
            highlighted ? highlightedBenefits : benefits);
        return clicked;
    }

    static GUIStyle Label(int size, FontStyle weight, Color color)
    {
        return new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = size,
            fontStyle = weight,
            normal = { textColor = color }
        };
    }
}
