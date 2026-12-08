using UnityEngine;

internal sealed class ChasquiHudStyle
{
    internal static readonly Rect Counters = new Rect(12, 14, 386, 54);
    internal static readonly Rect Objective = new Rect(18, 80, 250, 65);
    internal static readonly Rect Blessings = new Rect(1084, 14, 184, 68);
    internal const float CrownRecharge = 15f;
    static readonly Color Cream = new Color32(255, 238, 200, 255);
    static readonly Color Ink = new Color32(60, 35, 22, 255);
    static readonly Color Gold = new Color32(247, 188, 80, 255);

    readonly GUIStyle wood = Panel("Madera");
    readonly GUIStyle slot = Panel("Ranura");
    readonly GUIStyle parchment = Panel("Pergamino");
    readonly GUIStyle stone = Panel("Piedra");
    readonly Texture2D heart = Art("Corazon");
    readonly Texture2D quipu = Art("Quipu");
    readonly Texture2D coin = Art("Moneda");
    readonly Texture2D tail = Art("Cola");
    readonly Texture2D weave = Art("Tejido");
    readonly Texture2D[] symbols = { Blessing("Hoja"), Blessing("Vasija"), Blessing("Corona") };
    readonly Texture2D[] hollow = { Art("HojaVacia"), Art("VasijaVacia"), Art("CoronaVacia") };
    readonly GUIStyle counts = Label(23, FontStyle.Bold, Cream);
    readonly GUIStyle title = Label(26, FontStyle.Bold, Ink);
    readonly GUIStyle note = Label(17, FontStyle.Bold, Ink, true);
    readonly GUIStyle small = Label(16, FontStyle.Bold, Cream);
    readonly GUIStyle badge = Label(15, FontStyle.Bold, Cream);

    internal void DrawCounters(int health, int healthBeforeRation, float rationGlow, int healthBeforeHit, float hitPulse,
        int quipus, int requiredQuipus, int coins)
    {
        var life = new Rect(12, 14, 166, 54);
        var progress = new Rect(184, 14, 112, 54);
        var purse = new Rect(302, 14, 96, 54);
        Counter(life, false);
        Counter(progress, true);
        Counter(purse, false);

        var tint = GUI.color;
        for (int i = 0; i < 5; i++)
        {
            var bounds = new Rect(life.x + 9 + i * 30, life.y + 7, 27, 25);
            int fill = Mathf.Clamp(health - 2 * i, 0, 2);
            bool hitSlot = Mathf.Clamp(healthBeforeHit - 2 * i, 0, 2) > fill;
            float pulse = hitSlot ? hitPulse : 0f;
            bounds = new Rect(bounds.center - bounds.size * (.5f + pulse * .11f), bounds.size * (1f + pulse * .22f));
            GUI.color = Color.Lerp(new Color(.33f, .21f, .27f), new Color(1f, .57f, .54f), pulse);
            GUI.DrawTexture(bounds, heart, ScaleMode.StretchToFill, true);
            if (fill == 0)
                continue;
            bool healed = fill > Mathf.Clamp(healthBeforeRation - 2 * i, 0, 2);
            GUI.color = healed ? Color.Lerp(Color.white, new Color(1f, 1f, .55f), rationGlow) : Color.white;
            float fraction = fill * .5f;
            bounds.width *= fraction;
            GUI.DrawTextureWithTexCoords(bounds, heart, new Rect(0, 0, fraction, 1f));
        }
        GUI.color = tint;

        GUI.DrawTexture(new Rect(progress.x + 8, progress.y + 5, 40, 33), quipu, ScaleMode.ScaleToFit);
        GUI.Label(new Rect(progress.x + 44, progress.y + 3, 62, 36), $"{quipus}/{requiredQuipus}", counts);
        GUI.DrawTexture(new Rect(purse.x + 7, purse.y + 7, 25, 26), coin, ScaleMode.ScaleToFit);
        GUI.Label(new Rect(purse.x + 33, purse.y + 3, 57, 36), coins.ToString(), counts);
    }

    void Counter(Rect rect, bool woven)
    {
        var foundation = new Rect(rect.x, rect.y + 29, rect.width, 24);
        Draw(foundation, stone);
        Draw(new Rect(rect.x, rect.y, rect.width, 44), wood);
        if (woven)
            Weave(new Rect(rect.x + 9, rect.y + 40, rect.width - 18, 8));
    }

    internal void Mission(string text)
    {
        Rope(Objective.x + 14, 62, Objective.y + 11);
        Rope(Objective.xMax - 17, 62, Objective.y + 11);
        Note(Objective, text);
    }

    internal bool DrawBlessings(bool leaf, bool vase, bool crown, float remaining, bool canActivate)
    {
        Draw(Blessings, wood);
        Weave(new Rect(Blessings.x + 10, Blessings.y + 4, Blessings.width - 20, 7));
        Weave(new Rect(Blessings.x + 10, Blessings.yMax - 11, Blessings.width - 20, 7));
        DrawBlessing(0, leaf);
        DrawBlessing(1, vase);
        Rect crownSlot = BlessingSlot(2);
        bool ready = crown && remaining <= 0f && canActivate;
        bool pressed = ready && GUI.Button(crownSlot, GUIContent.none, GUIStyle.none);
        DrawBlessing(2, crown, crown && remaining > 0f ? .48f : 1f);
        if (ready && crownSlot.Contains(Event.current.mousePosition))
            Fill(new Rect(crownSlot.x + 5, crownSlot.yMax - 5, crownSlot.width - 10, 2), Gold);
        if (crown && remaining > 0f)
        {
            float progress = 1f - Mathf.Clamp01(remaining / CrownRecharge);
            var meter = new Rect(crownSlot.x + 6, crownSlot.yMax - 7, crownSlot.width - 12, 3);
            Fill(meter, Ink);
            meter.width *= progress;
            Fill(meter, Gold);
        }
        return pressed;
    }

    void DrawBlessing(int index, bool obtained, float brightness = 1f)
    {
        Rect rect = BlessingSlot(index);
        Draw(rect, slot);
        var previous = GUI.color;
        GUI.color = new Color(brightness, brightness, brightness);
        GUI.DrawTexture(new Rect(rect.x + 8, rect.y + 6, rect.width - 16, rect.height - 14),
            obtained ? symbols[index] : hollow[index], ScaleMode.ScaleToFit, true);
        GUI.color = previous;
    }

    static Rect BlessingSlot(int index) => new Rect(Blessings.x + 11 + index * 55, Blessings.y + 11, 52, 46);

    internal void Note(Rect rect, string text)
    {
        Draw(rect, parchment);
        GUI.Label(new Rect(rect.x + 10, rect.y + 4, rect.width - 20, rect.height - 8), text, note);
    }

    internal void StandPrompt(Vector2 anchor, string text)
    {
        var content = new GUIContent(text);
        float width = Mathf.Clamp(Mathf.Ceil(note.CalcSize(content).x) + 32f, 220f, 380f);
        float height = Mathf.Max(36f, Mathf.Ceil(note.CalcHeight(content, width - 20f)) + 14f);
        float x = Mathf.Clamp(anchor.x - width * .5f, 10f, 1270f - width);
        float y = Mathf.Clamp(anchor.y - height - 12f, 12f, 708f - height);
        Note(new Rect(x, y, width, height), text);
    }

    internal void Speech(Vector2 speaker, string text)
    {
        const float width = 358f;
        const float height = 46f;
        var rect = new Rect(Mathf.Clamp(speaker.x - width / 2f, 12f, 1268f - width),
            Mathf.Clamp(speaker.y - height - 7f, 22f, 660f), width, height);
        bool nearStatus = rect.Overlaps(Counters) || rect.Overlaps(Objective);
        bool nearBlessings = rect.Overlaps(Blessings);
        bool below = nearStatus || nearBlessings;
        if (below)
            rect.y = Mathf.Max(speaker.y + 34f, nearStatus ? Objective.yMax + 14f : Blessings.yMax + 14f);

        Draw(rect, parchment);
        float pointerX = Mathf.Clamp(speaker.x, rect.x + 14, rect.xMax - 14);
        var pointer = new Rect(pointerX - 8, below ? rect.y - 6 : rect.yMax - 2, 16, 8);
        GUI.DrawTextureWithTexCoords(pointer, tail, below ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1));
        var name = new Rect(rect.x + 16, rect.y - 12, 105, 23);
        Draw(name, wood);
        GUI.Label(name, "Guardiana", badge);
        GUI.Label(new Rect(rect.x + 10, rect.y + 10, rect.width - 20, rect.height - 14), text, note);
    }

    internal void WoodenLabel(Rect rect, string text)
    {
        Draw(rect, wood);
        GUI.Label(rect, text, small);
    }

    internal void Boss(Rect rect, string name, int health, int maximum)
    {
        Draw(rect, stone);
        GUI.Label(new Rect(rect.x + 7, rect.y + 3, rect.width - 14, 22), name, small);
        var track = new Rect(rect.x + 10, rect.y + 29, rect.width - 66, 12);
        Fill(track, Ink);
        var fill = new Rect(track.x + 2, track.y + 2,
            (track.width - 4) * Mathf.Clamp01(health / (float)maximum), track.height - 4);
        Fill(fill, Gold);
        GUI.Label(new Rect(rect.xMax - 56, rect.y + 24, 51, 22), $"{health}/{maximum}", badge);
    }

    internal bool Result(bool won, string summary)
    {
        Draw(new Rect(330, 245, 620, 220), parchment);
        GUI.Label(new Rect(345, 270, 590, 38), won ? "¡Misión cumplida!" : "Fin de la defensa", title);
        GUI.Label(new Rect(345, 314, 590, 32), summary, note);
        var button = new Rect(500, 370, 280, 56);
        bool pressed = GUI.Button(button, GUIContent.none, GUIStyle.none);
        WoodenLabel(button, won ? "Volver a jugar" : "Volver a intentar");
        if (button.Contains(Event.current.mousePosition))
            Fill(new Rect(button.x + 15, button.yMax - 12, button.width - 30, 2), Gold);
        return pressed;
    }

    internal void BlessingFrame(Rect rect, bool main, bool hover = false)
    {
        Draw(rect, main ? wood : hover ? parchment : slot);
        if (main)
            Weave(new Rect(rect.x + 12, rect.yMax - 13, rect.width - 24, 7));
    }

    internal static Color HighlightInk => Ink;

    void Weave(Rect rect) => GUI.DrawTextureWithTexCoords(rect, weave, new Rect(0, 0, rect.width / 32f, 1f));

    static void Rope(float x, float top, float bottom)
    {
        Fill(new Rect(x, top, 5, bottom - top), Ink);
        Fill(new Rect(x + 1, top + 1, 3, bottom - top - 2), new Color32(164, 111, 61, 255));
        for (float y = top + 2; y < bottom - 2; y += 5)
            Fill(new Rect(x + 1, y, 3, 1), new Color32(238, 183, 113, 255));
    }

    static void Fill(Rect rect, Color ink) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, ink, 0f, 0f);

    static void Draw(Rect rect, GUIStyle style)
    {
        if (Event.current.type == EventType.Repaint)
            style.Draw(rect, GUIContent.none, false, false, false, false);
    }

    static GUIStyle Panel(string name) => new GUIStyle
    {
        border = new RectOffset(7, 7, 7, 7),
        normal = { background = Art(name) }
    };

    static GUIStyle Label(int size, FontStyle weight, Color color, bool wrap = false) => new GUIStyle(GUI.skin.label)
    {
        alignment = TextAnchor.MiddleCenter,
        fontSize = size,
        fontStyle = weight,
        wordWrap = wrap,
        normal = { textColor = color }
    };

    static Texture2D Art(string name) => Resources.Load<Texture2D>("ChasquiHud/" + name);
    static Texture2D Blessing(string name) => Resources.Load<Texture2D>("ChasquiBendiciones/" + name);
}
