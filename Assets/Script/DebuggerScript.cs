using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class DebuggerScript : MonoBehaviour
{
    public bool debugOn = false;
    public int playerLevel = 0;
    public int requiredAmount = 10;
    public float timeLimit = 180;      
    public int sceneToStart = 1;       
    public MainMenu mainMenuCs;

    GameObject panel;
    InputField levelInput, sceneInput, amountInput, timeInput;

    void Start()
    {
        if (debugOn) Apply();
    }

    public void Apply()
    {
        if (!debugOn) return;
        ReadAll();

        MissionDataScript.playerData.level = playerLevel;
        MissionDataScript.requiredAmount = requiredAmount;
        MissionDataScript.timeLimit = timeLimit;
        MissionDataScript.timeLeft = timeLimit;
        MissionDataScript.amountCollected = 0;
        MissionDataScript.hasAcceptedMission = true;

        MissionDataScript.targetAnimal = MissionDataScript.GetAnimalName(sceneToStart);
        MissionDataScript.experienceReward = 20;
        MissionDataScript.missionObjective = $"Objective:\nCatch {requiredAmount} in {timeLimit:0.#} seconds";

        if (mainMenuCs != null) mainMenuCs.sceneToStart = sceneToStart;
    }

    public void SetPlayerLevel(int level) { playerLevel = level; }
    public void SetMissionCount(int count) { requiredAmount = count; }
    public void SetMissionTimeLimit(float seconds) { timeLimit = seconds; }

    void ReadAll()
    {
        if (panel == null) return;
        if (int.TryParse(levelInput.text, out var l)) playerLevel = Mathf.Max(0, l);
        if (int.TryParse(sceneInput.text, out var s))
            sceneToStart = Mathf.Clamp(s, 0, Mathf.Max(0, SceneManager.sceneCountInBuildSettings - 1));
        if (int.TryParse(amountInput.text, out var a)) requiredAmount = Mathf.Max(1, a);
        if (float.TryParse(timeInput.text, out var t)) timeLimit = Mathf.Max(1f, t);
        RefreshInputs();
    }

    void RefreshInputs()
    {
        levelInput.text = playerLevel.ToString();
        sceneInput.text = sceneToStart.ToString();
        amountInput.text = requiredAmount.ToString();
        timeInput.text = timeLimit.ToString();
    }


    public void ShowPanel()
    {
        debugOn = true;
        if (panel == null) BuildPanel();
        RefreshInputs();
        panel.SetActive(true);
    }

    public void EnableDebug()
    {
        ReadAll();
        debugOn = true;
        if (panel != null) panel.SetActive(false);
    }

    public void DisableDebug()
    {
        debugOn = false;
        MissionDataScript.LoadPlayerData();
        if (panel != null) panel.SetActive(false);
    }


    void BuildPanel()
    {
        var canvasGO = new GameObject("DebugCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        panel = canvasGO;

        var dim = Box("Dim", canvasGO.transform, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.6f));
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
        dim.offsetMin = dim.offsetMax = Vector2.zero;

        var card = Box("Card", canvasGO.transform, Vector2.zero, new Vector2(760, 560), new Color(0.06f, 0.15f, 0.16f, 1f));

        Label(card, "DEBUG MODE", 44, new Vector2(0, 225), new Vector2(700, 60), new Color(1f, 0.84f, 0.36f), true);

        levelInput = Row(card, "Player Level", 130, InputField.ContentType.IntegerNumber);
        sceneInput = Row(card, "Scene Index", 50, InputField.ContentType.IntegerNumber);
        amountInput = Row(card, "Target Amount", -30, InputField.ContentType.IntegerNumber);
        timeInput = Row(card, "Time Limit (sec)", -110, InputField.ContentType.DecimalNumber);

        Label(card, "Scene: 2 Paddy  3 Rabbit  4 Snake  5 Island", 22,
              new Vector2(0, -170), new Vector2(700, 32), new Color(0.72f, 0.78f, 0.75f), false);

        
        MakeButton(card, "Enable Debug", new Vector2(-165, -230), EnableDebug);
        MakeButton(card, "Disable Debug", new Vector2(165, -230), DisableDebug);

        panel.SetActive(false);
    }

    InputField Row(RectTransform parent, string title, float y, InputField.ContentType type)
    {
        var lbl = Label(parent, title, 28, new Vector2(-170, y), new Vector2(320, 50), new Color(0.95f, 0.93f, 0.87f), false);
        lbl.alignment = TextAnchor.MiddleLeft;

        var box = Box("Input_" + title, parent, new Vector2(190, y), new Vector2(280, 56), new Color(0.12f, 0.30f, 0.31f));
        var field = box.gameObject.AddComponent<InputField>();
        field.targetGraphic = box.GetComponent<Image>();

        var text = Label(box, "", 28, Vector2.zero, Vector2.zero, Color.white, false);
        var tr = text.rectTransform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(10, 4); tr.offsetMax = new Vector2(-10, -4);
        text.raycastTarget = true;

        field.textComponent = text;
        field.contentType = type;
        return field;
    }

    static RectTransform Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        go.GetComponent<Image>().color = color;
        return r;
    }

    static Text Label(Transform parent, string text, int size, Vector2 pos, Vector2 sz, Color color, bool bold)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = sz;
        r.anchoredPosition = pos;
        var t = go.AddComponent<Text>();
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
        var r = Box("Button_" + text, parent, pos, new Vector2(300, 64), Color.white);
        var img = r.GetComponent<Image>();
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = new Color(0.12f, 0.34f, 0.35f);
        cb.highlightedColor = new Color(0.20f, 0.52f, 0.50f);
        cb.pressedColor = new Color(0.08f, 0.24f, 0.25f);
        b.colors = cb;
        b.onClick.AddListener(action);
        Label(r, text, 26, Vector2.zero, new Vector2(300, 64), new Color(0.95f, 0.93f, 0.87f), true);
    }
}