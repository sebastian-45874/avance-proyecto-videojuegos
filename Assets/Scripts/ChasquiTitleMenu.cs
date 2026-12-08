using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ChasquiTitleMenu : MonoBehaviour
{
    const string GameplayScene = "Assets/Scenes/LosCultivos.unity";
    const string SoundPreference = "Chasqui.SoundEnabled";
    const float FadeDuration = .35f;
    static readonly Vector2 ArtworkSize = new Vector2(1672, 941);
    static readonly Color Ink = new Color32(7, 25, 33, 255);
    static readonly Color Cream = new Color32(255, 229, 180, 255);
    static readonly int MenuTime = Shader.PropertyToID("_MenuTime");

    [SerializeField] Texture2D artwork;
    [SerializeField] Texture2D soundLabelBackground;
    [SerializeField] Shader idleShader;

    Material idleMaterial;
    Button playButton;
    Button soundButton;
    GameObject mutedLabel;
    CanvasGroup fade;

    static bool SoundEnabled => PlayerPrefs.GetInt(SoundPreference, 1) != 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplySoundPreference()
    {
        AudioListener.volume = SoundEnabled ? 1f : 0f;
    }

    void Awake()
    {
        var cameraObject = new GameObject("Cámara del menú", typeof(Camera));
        cameraObject.transform.SetParent(transform, false);
        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Ink;
        camera.cullingMask = 0;

        var canvasObject = new GameObject("Interfaz del menú", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = ArtworkSize;

        var canvas = (RectTransform)canvasObject.transform;
        Stretch(AddGraphic<Image>(canvas, "Fondo", Ink).rectTransform);

        var plate = AddGraphic<RawImage>(canvas, "Portada", Color.white);
        plate.rectTransform.sizeDelta = ArtworkSize;
        plate.texture = artwork;
        idleMaterial = new Material(idleShader);
        plate.material = idleMaterial;

        var muted = AddGraphic<RawImage>(plate.rectTransform, "Sonido desactivado", Color.white);
        Place(muted.rectTransform, 128, 651, 344, 56);
        muted.texture = soundLabelBackground;
        mutedLabel = muted.gameObject;
        DrawMutedSpeaker(muted.rectTransform);

        var label = AddGraphic<Text>(muted.rectTransform, "Estado del sonido", Cream);
        Place(label.rectTransform, 84, 1, 260, 54);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 28;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleLeft;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 23;
        label.resizeTextMaxSize = 28;
        label.text = "Sonido: desactivado";
        UpdateSoundLabel();

        playButton = AddButton(plate.rectTransform, "Jugar", new Rect(108, 508, 372, 112));
        soundButton = AddButton(plate.rectTransform, "Sonido", new Rect(125, 649, 352, 60));
        LinkButtons(playButton, soundButton);
        LinkButtons(soundButton, playButton);
        playButton.onClick.AddListener(Play);
        soundButton.onClick.AddListener(ToggleSound);

        var input = new GameObject("Navegación del menú", typeof(EventSystem));
        input.transform.SetParent(transform, false);
        input.GetComponent<EventSystem>().firstSelectedGameObject = playButton.gameObject;
        input.AddComponent<InputSystemUIInputModule>();

        var curtain = AddGraphic<Image>(canvas, "Fundido", Ink);
        Stretch(curtain.rectTransform);
        fade = curtain.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0f;
        fade.blocksRaycasts = false;
    }

    void Update()
    {
        idleMaterial.SetFloat(MenuTime, Time.unscaledTime);
    }

    void OnDestroy()
    {
        if (idleMaterial != null)
            Destroy(idleMaterial);
    }

    void ToggleSound()
    {
        PlayerPrefs.SetInt(SoundPreference, SoundEnabled ? 0 : 1);
        PlayerPrefs.Save();
        ApplySoundPreference();
        UpdateSoundLabel();
    }

    void UpdateSoundLabel()
    {
        mutedLabel.SetActive(!SoundEnabled);
    }

    void Play()
    {
        if (!playButton.interactable)
            return;

        if (!Application.CanStreamedLevelBeLoaded(GameplayScene))
        {
            Debug.LogError("Agrega LosCultivos a la lista de escenas de la build para iniciar el juego.", this);
            return;
        }

        playButton.interactable = false;
        soundButton.interactable = false;
        StartCoroutine(FadeToGame());
    }

    IEnumerator FadeToGame()
    {
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < FadeDuration)
        {
            float progress = (Time.unscaledTime - start) / FadeDuration;
            fade.alpha = Mathf.SmoothStep(0f, 1f, progress);
            yield return null;
        }

        fade.alpha = 1f;
        yield return SceneManager.LoadSceneAsync(GameplayScene, LoadSceneMode.Single);
    }

    static Button AddButton(RectTransform parent, string title, Rect bounds)
    {
        var surface = AddGraphic<Image>(parent, title, Color.white);
        Place(surface.rectTransform, bounds.x, bounds.y, bounds.width, bounds.height);
        surface.raycastTarget = true;
        var button = surface.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;
        button.colors = new ColorBlock
        {
            normalColor = Color.clear,
            highlightedColor = new Color(1f, .88f, .58f, .12f),
            pressedColor = new Color(.21f, .09f, .04f, .28f),
            selectedColor = new Color(1f, .88f, .58f, .10f),
            disabledColor = Color.clear,
            colorMultiplier = 1f,
            fadeDuration = .12f
        };
        surface.canvasRenderer.SetColor(Color.clear);
        return button;
    }

    static void LinkButtons(Button button, Button other)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = other,
            selectOnDown = other
        };
    }

    static void DrawMutedSpeaker(RectTransform parent)
    {
        Place(AddGraphic<Image>(parent, "Base del altavoz", Cream).rectTransform, 13, 21, 16, 17);
        Place(AddGraphic<Image>(parent, "Altavoz", Cream).rectTransform, 26, 12, 10, 35);
        var cross = AddGraphic<Text>(parent, "Altavoz silenciado", Cream);
        Place(cross.rectTransform, 40, 0, 27, 56);
        cross.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        cross.fontSize = 30;
        cross.alignment = TextAnchor.MiddleCenter;
        cross.text = "×";
    }

    static T AddGraphic<T>(RectTransform parent, string title, Color color) where T : Graphic
    {
        var item = new GameObject(title, typeof(RectTransform), typeof(T));
        item.transform.SetParent(parent, false);
        var graphic = item.GetComponent<T>();
        graphic.color = color;
        graphic.raycastTarget = false;
        return graphic;
    }

    static void Place(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
