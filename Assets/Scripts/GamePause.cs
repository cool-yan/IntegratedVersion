using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

// Esc pause screen with Resume and Main Menu. Builds its own UI at runtime, so it
// only needs adding to one object per scene. Simple flat boxes, like the game's HUD.
public class GamePause : MonoBehaviour
{
    public InGameControlsUIManagerScript igc;
    public string mainMenuScene = "MainMenu";
    public TMP_Text playerProfile;

    // player components that must stop reading input while the game is paused
    static readonly string[] MutedTypes =
    {
        "FirstPersonPlayer", "FirstPersonController", "StarterAssetsInputs",
        "Rifle22", "RabbitLevelManager", "BasicRigidBodyPush"
    };

    readonly List<Behaviour> muted = new List<Behaviour>();
    GameObject panel;
    bool paused;

    void Awake()
    {
        GameSettings.Apply();
        BuildUI();
        panel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        if (playerProfile != null)
            playerProfile.text = "Level: " + MissionDataScript.playerData.level;
    }

    void Start()
    {
        if (igc != null)
            igc.SetObjective("Go to white board and take some mission");
    }

    static bool EscPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void Update()
    {
        if (EscPressed()) SetPaused(!paused);
    }

    public void Resume() { SetPaused(false); }

    public void BackToMainMenu()
    {
        if (paused) MutePlayer(false);
        paused = false;
        MissionDataScript.isPause = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (panel != null) panel.SetActive(false);

        enabled = false;

        MissionDataScript.hasAcceptedMission = false;
        LoadingManager.Instance.Load(0);
    }

    void SetPaused(bool value)
    {
        if (paused == value) return;
        paused = value;

        MutePlayer(paused);
        MissionDataScript.isPause = paused;   // 让蛇、兔子管理器等也能感知暂停

        Time.timeScale = paused ? 0f : 1f;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
        if (panel != null) panel.SetActive(paused);
    }

    void MutePlayer(bool mute)
    {
        if (mute)
        {
            muted.Clear();
            var p = GameObject.FindWithTag("Player");
            if (p == null) return;
            foreach (var b in p.GetComponentsInChildren<Behaviour>())
            {
                if (b == null || !b.enabled) continue;
                if (System.Array.IndexOf(MutedTypes, b.GetType().Name) < 0) continue;
                b.enabled = false;
                muted.Add(b);
            }
        }
        else
        {
            foreach (var b in muted) if (b != null) b.enabled = true;
            muted.Clear();
        }
    }

    // ---------- runtime UI ----------

    void BuildUI()
    {
        EnsureEventSystem();

        var canvasGO = new GameObject("PauseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        panel = canvasGO;

        var dim = Box("Dim", canvasGO.transform, Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.05f, 0.75f));
        Stretch(dim);

        var card = Box("Card", canvasGO.transform, new Vector2(0, 20), new Vector2(620, 400), new Color(0.06f, 0.15f, 0.16f, 1f));
        AddShadow(card.gameObject);

        Label(card.transform, "PAUSED", 54, new Vector2(0, 118), new Vector2(560, 66), new Color(1f, 0.84f, 0.36f), true);
        Label(card.transform, "Field work in progress", 22, new Vector2(0, 66), new Vector2(560, 32),
              new Color(0.86f, 0.90f, 0.87f), false);

        MakeButton(card.transform, "Resume", new Vector2(0, -6), Resume);
        MakeButton(card.transform, "Main Menu", new Vector2(0, -104), BackToMainMenu);

        Label(card.transform, "Esc resumes", 18, new Vector2(0, -170), new Vector2(560, 28),
              new Color(0.72f, 0.78f, 0.75f), false);
    }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    static RectTransform Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        go.GetComponent<UnityEngine.UI.Image>().color = color;
        return r;
    }

    static void AddShadow(GameObject go)
    {
        var s = go.AddComponent<Shadow>();
        s.effectColor = new Color(0, 0, 0, 0.55f);
        s.effectDistance = new Vector2(0, -10);
    }

    static UnityEngine.UI.Text Label(Transform parent, string text, int size, Vector2 pos, Vector2 sz, Color color, bool bold)
    {
        // its own object: uGUI allows only one Graphic (Image or Text) per GameObject
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = sz;
        r.anchoredPosition = pos;
        var t = go.AddComponent<UnityEngine.UI.Text>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    static void MakeButton(Transform parent, string text, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        var r = Box("Button_" + text, parent, pos, new Vector2(420, 76), Color.white);
        var img = r.GetComponent<UnityEngine.UI.Image>();
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = new Color(0.12f, 0.34f, 0.35f);
        cb.highlightedColor = new Color(0.20f, 0.52f, 0.50f);
        cb.pressedColor = new Color(0.08f, 0.24f, 0.25f);
        cb.selectedColor = new Color(0.16f, 0.44f, 0.43f);
        cb.fadeDuration = 0.1f;
        b.colors = cb;
        b.onClick.AddListener(action);
        Label(r, text, 30, Vector2.zero, new Vector2(420, 76), new Color(0.95f, 0.93f, 0.87f), true);
    }
}