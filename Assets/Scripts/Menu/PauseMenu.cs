using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Esc pauses the game in every level: Continuar / Menu / Sair.
// It creates itself when the game starts (no need to add it to any scene) and lives across scenes.
// Not available in the main menu and the credits.
public class PauseMenu : MonoBehaviour
{
    static readonly string[] NoPauseScenes = { "00_Menu", "14_Creditos" };
    const string MenuScene = "00_Menu";

    static PauseMenu instance;

    GameObject root;
    bool paused;
    float previousTimeScale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("PauseMenu");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PauseMenu>();
    }

    void Awake()
    {
        BuildUI();
        root.SetActive(false);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (paused) Resume();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
        if (System.Array.IndexOf(NoPauseScenes, SceneManager.GetActiveScene().name) >= 0) return;

        if (paused) Resume();
        else Pause();
    }

    void Pause()
    {
        paused = true;
        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        EnsureEventSystem();
        root.SetActive(true);
    }

    void Resume()
    {
        paused = false;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = false;
        root.SetActive(false);
    }

    void GoToMenu()
    {
        Resume();
        SceneTransition.LoadScene(MenuScene, 0f, 0.6f);
    }

    void QuitGame()
    {
        Resume();
        SceneTransition.Quit(0f);
    }

    // ------------------------------------------------------------------ UI built in code
    static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    static Font PickFont()
    {
        // the pixel font the narrator uses, if it is loaded; otherwise Unity's built-in font
        foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
            if (f != null && f.name.Contains("JazzCreate")) return f;
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    void BuildUI()
    {
        root = new GameObject("PauseCanvas");
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;   // above the game, below the scene fade (999)
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        var dim = NewImage("Escurecer", root.transform, new Color(0.03f, 0.02f, 0.08f, 0.7f));
        Stretch(dim.rectTransform);

        var panel = NewImage("Painel", root.transform, new Color(0.10f, 0.07f, 0.18f, 0.95f));
        panel.rectTransform.sizeDelta = new Vector2(560, 520);
        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.85f, 0.75f, 1f, 0.9f);
        outline.effectDistance = new Vector2(4, -4);

        var font = PickFont();
        var title = NewText("Titulo", panel.transform, "PAUSADO", font, 64, new Color(1f, 0.92f, 0.7f));
        title.rectTransform.anchoredPosition = new Vector2(0, 170);
        title.rectTransform.sizeDelta = new Vector2(520, 90);

        NewButton(panel.transform, "Continuar", font, new Vector2(0, 40), Resume);
        NewButton(panel.transform, "Menu", font, new Vector2(0, -70), GoToMenu);
        NewButton(panel.transform, "Sair", font, new Vector2(0, -180), QuitGame);
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    static Text NewText(string name, Transform parent, string text, Font font, int size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        var o = go.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.8f);
        o.effectDistance = new Vector2(3, -3);
        return t;
    }

    static void NewButton(Transform parent, string label, Font font, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        var img = NewImage("Botao_" + label, parent, new Color(0.25f, 0.18f, 0.40f, 1f));
        img.rectTransform.sizeDelta = new Vector2(360, 86);
        img.rectTransform.anchoredPosition = position;
        var button = img.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1.35f, 1.25f, 1.1f, 1f);
        colors.pressedColor = new Color(0.8f, 0.75f, 0.9f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        var text = NewText("Texto", img.transform, label, font, 44, Color.white);
        Stretch(text.rectTransform);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
