using System.Collections;
using System.Collections.Generic;
using UnityEngine;

internal sealed class ChasquiRoute : MonoBehaviour
{
    readonly List<Sprite> art = new List<Sprite>();
    readonly List<SpriteRenderer> lanterns = new List<SpriteRenderer>();
    Material material;
    (BoxCollider2D Block, Transform Left, Transform Right) maizeGate, returnGate;
    readonly GameObject[] letters = new GameObject[3];
    int reading = -1;
    float readUntil;
    Sprite litLantern;
    SpriteRenderer messenger, message;
    static readonly string[] LetterTitles = { "Carta · Los Cultivos", "Carta · El Sendero", "Carta · La Plaza" };
    static readonly string[] LetterTexts =
    {
        "Los tres quipus guardan la ruta de la aldea. Esquiva a un lado cuando el Vigía baje los hombros.",
        "Encontrarás raciones antes del cruce. Usa las rocas de El Sendero para cubrirte de la honda.",
        "Sigue los faroles hasta la plaza. Sal de las grietas encendidas y ataca cuando el Centinela baje la maza."
    };

    internal void Configure(Material spriteMaterial, Transform player)
    {
        material = spriteMaterial;
        Sprite post = Art("493121 79502e a87344", new[] {
            "..22..", ".2332.", ".2332.", ".2312.", ".2312.", ".2312.", ".2312.", ".1111." });
        Sprite slats = Art("43291c 745032 b9844e dba66a", new[] {
            ".13.13.13.13.", ".23.23.23.23.", "2333333333331", "1244444444441",
            ".23.23.23.23.", "2333333333331", "1244444444441", ".11.11.11.11." });
        maizeGate = MakeGate("Cerca del maizal", ChasquiRouteMap.MaizeGate, post, slats);
        returnGate = MakeGate("Cerca del atajo", ChasquiRouteMap.ReturnGate, post, slats);

        Sprite unlit = Lantern(false);
        litLantern = Lantern(true);
        var row = new GameObject("Faroles de La Plaza");
        row.transform.SetParent(transform, false);
        for (int i = 0; i < ChasquiRouteMap.LanternPoints.Length; i++)
        {
            Vector2 position = ChasquiRouteMap.LanternPoints[i];
            var lantern = Place($"Farol {i + 1}", unlit, position, 1.55f);
            lantern.transform.SetParent(row.transform, true);
            lanterns.Add(lantern);
        }

        Sprite bundle = Art("573524 b5854c f5d394 ffe7ae a75530", new[] {
            "..12221..", ".1344431.", "134444431", "135555531", "135555531",
            "134444431", ".1322231.", "..11111.." });
        messenger = player.GetComponent<SpriteRenderer>();
        message = Place("Mensaje del Chasqui", bundle, player.position, .82f);
        message.transform.SetParent(player, true);
        message.gameObject.SetActive(false);
        letters[0] = Place(LetterTitles[0], bundle, (Vector2)player.position + new Vector2(2.05f, -.45f), 1.42f).gameObject;
        for (int i = 1; i < letters.Length; i++)
        {
            letters[i] = Place(LetterTitles[i], bundle, ChasquiRouteMap.LetterPoints[i], 1.42f).gameObject;
            letters[i].SetActive(false);
        }
    }

    (BoxCollider2D, Transform, Transform) MakeGate(string name, Vector2 gate, Sprite post, Sprite slats)
    {
        var closure = new GameObject(name);
        closure.transform.SetParent(transform, false);
        closure.transform.position = gate;
        closure.layer = LayerMask.NameToLayer("Obstaculos");
        var block = closure.AddComponent<BoxCollider2D>();
        block.size = new Vector2(1.65f, .26f);
        Place("Poste de la cerca", post, gate + Vector2.left * .92f, 2.6f);
        Place("Poste de la cerca", post, gate + Vector2.right * .92f, 2.6f);
        var left = Place("Hoja izquierda de la cerca", slats, gate + Vector2.left * .43f, 1.75f).transform;
        var right = Place("Hoja derecha de la cerca", slats, gate + Vector2.right * .43f, 1.75f).transform;
        return (block, left, right);
    }

    internal void OpenGate()
    {
        maizeGate.Block.enabled = false;
        StartCoroutine(SlideGate(maizeGate.Left, maizeGate.Right));
        letters[1].SetActive(true);
    }

    internal void OpenReturn()
    {
        returnGate.Block.enabled = false;
        StartCoroutine(SlideGate(returnGate.Left, returnGate.Right));
    }

    IEnumerator SlideGate(Transform leftDoor, Transform rightDoor)
    {
        Vector3 left = leftDoor.position;
        Vector3 right = rightDoor.position;
        const float duration = .48f;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float offset = Mathf.SmoothStep(0, .74f, elapsed / duration);
            leftDoor.position = left + Vector3.left * offset;
            rightDoor.position = right + Vector3.right * offset;
            yield return null;
        }
        leftDoor.position = left + Vector3.left * .74f;
        rightDoor.position = right + Vector3.right * .74f;
    }

    internal void LightLanterns()
    {
        foreach (var lantern in lanterns)
            lantern.sprite = litLantern;
        letters[2].SetActive(true);
    }

    internal void CollectLetters(Vector2 player)
    {
        for (int i = 0; i < letters.Length; i++)
        {
            var letter = letters[i];
            if (!letter.activeSelf || Vector2.Distance(player, letter.transform.position) > .66f)
                continue;
            letter.SetActive(false);
            reading = i;
            readUntil = Time.unscaledTime + 8.5f;
        }
    }

    internal void DrawLetter(ChasquiHudStyle hud)
    {
        if (reading < 0 || Time.unscaledTime >= readUntil) return;
        hud.Note(new Rect(841, 510, 420, 86), LetterTexts[reading]);
        hud.WoodenLabel(new Rect(857, 495, 185, 27), LetterTitles[reading]);
    }

    internal void OpenExit(Vector2 exit)
    {
        message.gameObject.SetActive(true);
        var flag = Art("453322 754b30 b78150 348679 f9cc75 a54838", new[] {
            ".11.........", ".1311111111.", ".1344444461.", ".1344544661.", ".1345554461.",
            ".1344544661.", ".1344444461.", ".1311111111.", ".13.........", ".13.........",
            ".13.........", ".13.........", "11211.......", "11111......." });
        Place("Hito de salida de la aldea", flag, exit + new Vector2(0f, .75f), 2.6f);
    }

    void LateUpdate()
    {
        if (message == null || !message.gameObject.activeSelf)
            return;
        message.transform.localPosition = new Vector3(messenger.flipX ? -.26f : .26f, .45f);
        message.sortingOrder = messenger.sortingOrder + 3;
    }

    Sprite Lantern(bool lit)
    {
        string glass = lit ? "a95c2f f6ba58 fff0a2" : "513a2e 66584a 78634c";
        return Art("493020 805336 c58e54 a66a3f " + glass, new[] {
            ".....111.....", "...1123211...", "..123333321..", "..111111111..", "...1555551...",
            "...1567651...", "...1577751...", "...1567651...", "...1555551...", "..112121211..",
            "....12321....", ".....121.....", ".....121.....", ".....121.....", ".....121.....",
            ".....121.....", "....11211....", "...1122211...", "...1111111..." });
    }

    SpriteRenderer Place(string label, Sprite sprite, Vector2 position, float scale)
    {
        var item = new GameObject(label);
        item.transform.SetParent(transform, false);
        item.transform.position = position;
        item.transform.localScale = Vector3.one * scale;
        var renderer = item.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.sortingOrder = 1000 - Mathf.RoundToInt(position.y * 10f);
        return renderer;
    }

    Sprite Art(string palette, string[] rows)
    {
        var sprite = ChasquiBlessingArt.Draw(palette, rows);
        sprite.name = "Ruta · " + art.Count;
        art.Add(sprite);
        return sprite;
    }

    void OnDestroy()
    {
        foreach (var sprite in art)
        {
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }
}
