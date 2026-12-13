using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

// Tools > Build Main Menu                 builds the menu in the open scene
// Tools > Add All Scenes To Build Settings puts MainMenu first, then every other scene
public static class BuildMainMenu
{
    static Font font;
    static Sprite rounded;
    static Sprite tickSprite;

    // Palette sampled from the Office scene, so the menu belongs to the same world:
    // cream wall, teal wainscot, wood floor, red carpet, dark beams, warm lamps.
    static readonly Color Cream = new Color(0.95f, 0.93f, 0.87f);
    static readonly Color CreamDim = new Color(0.72f, 0.71f, 0.66f);
    static readonly Color Muted = new Color(0.62f, 0.62f, 0.58f);
    static readonly Color Ivory = new Color(0.94f, 0.91f, 0.82f);
    static readonly Color Amber = new Color(1.00f, 0.80f, 0.46f);
    static readonly Color Gold = new Color(1.00f, 0.84f, 0.36f);
    static readonly Color GoldDim = new Color(0.55f, 0.48f, 0.32f);
    static readonly Color PanelFill = new Color(0.043f, 0.055f, 0.065f, 0.96f);
    static readonly Color PanelEdge = new Color(1.00f, 0.84f, 0.36f, 0.16f);

    const string MusicPath = "Assets/Audio/Music/MainMenuChill.wav";

    [MenuItem("Tools/Build Main Menu")]
    static void Build()
    {
        font = LoadFont();
        rounded = MakeRounded();
        tickSprite = MakeTick();
        Sprite bgSprite = MenuPainter.MenuBackdrop();
        var rainFar = MenuNight.RainStreaks();
        var rainNear = MenuNight.RainDrops();

        var old = GameObject.Find("MainMenuCanvas");
        if (old != null) Object.DestroyImmediate(old);
        var oldEs = GameObject.Find("EventSystem");
        if (oldEs != null) Object.DestroyImmediate(oldEs);

        var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif

        var cg = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(cg, "Build Main Menu");
        cg.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cg.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        var menu = cg.AddComponent<MainMenu>();

        // --- the lagoon at night, full screen ---
        var bg = Stretch("Background", cg.transform);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = bgSprite; bgImg.color = Color.white; bgImg.raycastTarget = false;

        // --- rain sliding down the glass: two sheets, the near one slower and fatter ---
        RawImage farSheet = RainSheet(cg.transform, "RainFar", rainFar, new Vector2(5.2f, 1.9f), 0.055f);
        RawImage nearSheet = RainSheet(cg.transform, "RainNear", rainNear, new Vector2(3.4f, 1.6f), 0.065f);

        var glow = Stretch("LampGlow", cg.transform);
        var glowImg = glow.gameObject.AddComponent<Image>();
        glowImg.sprite = MenuNight.GlowTex();
        glowImg.type = Image.Type.Simple;
        glowImg.color = new Color(1.00f, 0.84f, 0.55f, 0.10f);
        glowImg.raycastTarget = false;
        glow.anchorMin = new Vector2(0.55f, 0.18f);
        glow.anchorMax = new Vector2(1.05f, 0.78f);
        glow.offsetMin = glow.offsetMax = Vector2.zero;

        var rain = cg.AddComponent<RainWindow>();
        rain.layers = new[]
        {
            new RainWindow.Layer { image = farSheet,  speed = 0.55f, drift = 0.030f },
            new RainWindow.Layer { image = nearSheet, speed = 0.12f, drift = 0.008f },
        };
        rain.lampGlow = glowImg;

        // ================= the title card =================
        var titleRoot = Stretch("TitleScreen", cg.transform).gameObject;
        var titleGroup = titleRoot.AddComponent<CanvasGroup>();

        var veil = Stretch("Veil", titleRoot.transform);
        var veilImg = veil.gameObject.AddComponent<Image>();
        veilImg.color = new Color(0.008f, 0.014f, 0.020f, 0.42f);

        var tHalo = Stretch("TitleHalo", titleRoot.transform);
        var tHaloImg = tHalo.gameObject.AddComponent<Image>();
        tHaloImg.sprite = MenuNight.GlowTex();
        tHaloImg.color = new Color(1.00f, 0.80f, 0.46f, 0.030f);
        tHaloImg.raycastTarget = false;
        tHalo.anchorMin = new Vector2(0.22f, 0.44f);
        tHalo.anchorMax = new Vector2(0.78f, 0.96f);
        tHalo.offsetMin = tHalo.offsetMax = Vector2.zero;

        var bigTitle = Label(titleRoot.transform, "BigTitle", "DANGER?", 168,
                             new Vector2(0, 150), new Vector2(1400, 200), Gold, true, false);
        AddShadow(bigTitle.gameObject, new Color(0, 0, 0, 0.85f), new Vector2(6, -7));
        AddShadow(bigTitle.gameObject, new Color(0.55f, 0.34f, 0.14f, 0.55f), new Vector2(2, -3));

        var bigSub = Label(titleRoot.transform, "BigSub", "MORE LIKE, IN DANGER!", 52,
                           new Vector2(0, 24), new Vector2(1400, 70), Ivory, true, false);
        AddShadow(bigSub.gameObject, new Color(0, 0, 0, 0.85f), new Vector2(3, -4));

        var tRule = UI("TitleRuleScreen", titleRoot.transform, new Vector2(0, -30), new Vector2(560, 3));
        tRule.gameObject.AddComponent<Image>().color = new Color(1.00f, 0.84f, 0.36f, 0.75f);

        var blurb = Label(titleRoot.transform, "Blurb", "A RESERVE OVERRUN BY INVASIVE SPECIES", 24,
                          new Vector2(0, -72), new Vector2(1400, 40), new Color(0.78f, 0.78f, 0.73f), false, false);
        AddShadow(blurb.gameObject, new Color(0, 0, 0, 0.7f), new Vector2(2, -2));

        var press = Label(titleRoot.transform, "PressEnter", "PRESS ENTER", 38,
                          new Vector2(0, -230), new Vector2(800, 60), Cream, true, false);
        AddShadow(press.gameObject, new Color(0, 0, 0, 0.8f), new Vector2(3, -3));

        var tFoot = Label(titleRoot.transform, "TitleFooter", "GROUP 2  ·  CHENG TZE HAO  ·  KOO JIE SHENG  ·  YAN KYAR SHAN  ·  TAN GUAN JIE", 17,
                          new Vector2(0, -450), new Vector2(1600, 30), new Color(0.56f, 0.56f, 0.53f), false, false);

        // ================= the menu =================
        var menuRoot = Stretch("MenuRoot", cg.transform);
        var menuGroup = menuRoot.gameObject.AddComponent<CanvasGroup>();

        var halo = new GameObject("TitleHalo", typeof(RectTransform));
        halo.transform.SetParent(menuRoot, false);
        var haloRect = halo.GetComponent<RectTransform>();
        haloRect.anchorMin = haloRect.anchorMax = new Vector2(0f, 0.5f);
        haloRect.pivot = new Vector2(0f, 0.5f);
        haloRect.sizeDelta = new Vector2(1400, 620);
        haloRect.anchoredPosition = new Vector2(-140f, 280f);
        var haloImg = halo.AddComponent<Image>();
        haloImg.sprite = MenuNight.GlowTex();
        haloImg.color = new Color(1.00f, 0.78f, 0.45f, 0.045f);
        haloImg.raycastTarget = false;

        var title = LabelLeft(menuRoot, "Title", "DANGER?", 92, new Vector2(150, 306), new Vector2(1300, 118), Gold, true);
        AddShadow(title.gameObject, new Color(0, 0, 0, 0.80f), new Vector2(5, -6));
        AddShadow(title.gameObject, new Color(0.55f, 0.34f, 0.14f, 0.55f), new Vector2(2, -3));

        var line2 = LabelLeft(menuRoot, "TitleLine2", "MORE LIKE, IN DANGER!", 36,
                              new Vector2(158, 226), new Vector2(1200, 52), Ivory, true);
        AddShadow(line2.gameObject, new Color(0, 0, 0, 0.85f), new Vector2(3, -3));

        var rule = UI("TitleRule", menuRoot, new Vector2(158, 180), new Vector2(300, 3));
        rule.anchorMin = rule.anchorMax = new Vector2(0, 0.5f);
        rule.pivot = new Vector2(0, 0.5f);
        rule.gameObject.AddComponent<Image>().color = new Color(1.00f, 0.84f, 0.36f, 0.85f);

        var play = Item(menuRoot, "PlayButton", "Play", 46, new Vector2(152, 88), menu.Play);
        var playLabel = play.GetComponentInChildren<Text>();
        var playFx = play.GetComponent<MenuItemFx>();

        // the little LOCKED tag that sits beside Play until the briefing has been read
        var chip = UI("PlayLockChip", menuRoot, new Vector2(316, 92), new Vector2(126, 34));
        chip.anchorMin = chip.anchorMax = new Vector2(0f, 0.5f);
        chip.pivot = new Vector2(0f, 0.5f);
        var chipBg = chip.gameObject.AddComponent<Image>();
        chipBg.sprite = rounded; chipBg.type = Image.Type.Sliced;
        chipBg.color = new Color(0.16f, 0.15f, 0.12f, 0.75f);
        var chipLabel = Label(chip, "Text", "LOCKED", 16, Vector2.zero, new Vector2(120, 30),
                              new Color(0.86f, 0.72f, 0.42f), true, false);
        chipLabel.raycastTarget = false;

        Item(menuRoot, "HowToButton", "How to Play", 46, new Vector2(152, 8), menu.ToggleHowTo);
        Item(menuRoot, "OptionsButton", "Options", 46, new Vector2(152, -72), menu.ToggleOptions);
        Item(menuRoot, "CreditsButton", "Credits", 46, new Vector2(152, -152), menu.ToggleCredits);
        Item(menuRoot, "QuitButton", "Quit", 46, new Vector2(152, -232), menu.Quit);

        menu.messageText = LabelLeft(menuRoot, "Message", "", 23,
                                     new Vector2(152, -306), new Vector2(900, 40), Gold, true);

        var foot = LabelLeft(menuRoot, "Footer", "An educational game about invasive species", 21,
                             new Vector2(152, -462), new Vector2(900, 34), new Color(0.80f, 0.80f, 0.75f, 0.70f), false);
        AddShadow(foot.gameObject, new Color(0, 0, 0, 0.6f), new Vector2(2, -2));

        // ================= overlays =================
        menu.howToPanel = MakeHowToPanel(menuRoot, menu);
        menu.creditsPanel = MakeCreditsPanel(menuRoot, menu.ToggleCredits);
        menu.optionsPanel = MakeOptionsPanel(menuRoot, menu);

        menu.titleScreen = titleRoot;
        menu.titleGroup = titleGroup;
        menu.pressPrompt = press;
        menu.menuGroup = menuGroup;
        menu.playLabel = playLabel;
        menu.playFx = playFx;
        menu.playLockChip = chip.gameObject;

        // --- the music ---
        var musicGo = new GameObject("MenuMusic", typeof(AudioSource));
        musicGo.transform.SetParent(cg.transform, false);
        var src = musicGo.GetComponent<AudioSource>();
        src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
        if (src.clip == null) Debug.LogWarning("Main menu: no music at " + MusicPath + ". Run Tools > Build Menu Music.");
        src.playOnAwake = false;
        src.loop = true;
        var mm = musicGo.AddComponent<MenuMusic>();
        mm.source = src;
        mm.volume = 0.55f;

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Selection.activeGameObject = cg;
        Debug.Log("Main menu built. Press Ctrl+S to save the scene.");
    }

    [MenuItem("Tools/Add All Scenes To Build Settings")]
    static void AddScenes()
    {
        var paths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(p => p.Contains("MainMenu") ? 0 : 1).ThenBy(p => p).ToList();
        var list = new List<EditorBuildSettingsScene>();
        foreach (var p in paths) list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("Added " + list.Count + " scene(s) to Build Settings. MainMenu is first.");
    }

    // ---------- overlays ----------

    // dimmed full-screen backdrop with the panel every overlay shares
    static GameObject Overlay(string name, Transform parent, out RectTransform panel)
    {
        var root = Stretch(name, parent).gameObject;
        var dim = root.AddComponent<Image>();
        dim.color = new Color(0.006f, 0.012f, 0.018f, 0.80f);

        panel = UI("Panel", root.transform, Vector2.zero, new Vector2(1200, 800));
        var pimg = panel.gameObject.AddComponent<Image>();
        pimg.sprite = rounded; pimg.type = Image.Type.Sliced;
        pimg.color = PanelFill;
        AddShadow(panel.gameObject, new Color(0, 0, 0, 0.75f), new Vector2(0, -18));

        var edge = UI("Edge", panel, Vector2.zero, new Vector2(1190, 790));
        var eimg = edge.gameObject.AddComponent<Image>();
        eimg.sprite = rounded; eimg.type = Image.Type.Sliced;
        eimg.color = new Color(0.10f, 0.125f, 0.150f); eimg.raycastTarget = false;

        var rim = UI("TopRim", panel, new Vector2(0, 386), new Vector2(1020, 2));
        rim.gameObject.AddComponent<Image>().color = new Color(1.00f, 0.80f, 0.46f, 0.40f);

        return root;
    }

    static Text PanelHeading(RectTransform panel, string text, float y)
    {
        var h = Label(panel, "Heading", text, 40, new Vector2(0, y), new Vector2(900, 54), Gold, true, false);
        AddShadow(h.gameObject, new Color(0, 0, 0, 0.55f), new Vector2(2, -3));
        return h;
    }

    // ---------- how to play, in three tabs ----------

    static GameObject MakeHowToPanel(Transform parent, MainMenu menu)
    {
        RectTransform panel;
        var root = Overlay("HowToPanel", parent, out panel);
        PanelHeading(panel, "HOW TO PLAY", 330);

        // three tabs across the top of the panel
        var tabNames = new[] { "BRIEFING", "CONTROLS", "RULES" };
        var tabs = new Button[3];
        var tabLabels = new Text[3];
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            var b = BareTab(panel, "Tab_" + tabNames[i], tabNames[i], new Vector2(-320 + i * 320, 262));
            UnityEventTools.AddIntPersistentListener(b.onClick, menu.ShowHowToPage, index);
            tabs[i] = b;
            tabLabels[i] = b.GetComponentInChildren<Text>();
        }

        // ---- page 1: the briefing ----
        var page1 = Page(panel);
        float ay = 0f, by = 0f;
        ay = HeadingAt(page1, "THE JOB", 0, ay);
        ay = BodyAt(page1, "You are a ranger on a reserve that is being overrun by invasive species. Every animal out there is a job that needs doing.", 0, ay, 500) + 24f;
        ay = HeadingAt(page1, "WHAT A MISSION IS", 0, ay);
        ay = BulletAt(page1, "Take a mission from the board in the office: walk up to it and press E.", 0, ay, 500);
        ay = BulletAt(page1, "Each mission names the species, the number to catch, and how long you have. Difficulties run from EASY to HARD.", 0, ay, 500);
        ay = BulletAt(page1, "Catch them with the right equipment before the clock reaches zero.", 0, ay, 500);

        by = HeadingAt(page1, "REWARDS", 560, by);
        by = BodyAt(page1, "Finishing a mission earns skill points. Spend them in the skill tree on health, stamina and equipment, and the upgrades are permanent.", 560, by, 500) + 24f;
        by = HeadingAt(page1, "REMEMBER", 560, by);
        by = BulletAt(page1, "You may keep catching animals after the goal is met, until time runs out.", 560, by, 500);
        by = BulletAt(page1, "Leaving the mission area, or running out of health, ends the run.", 560, by, 500);
        by = BulletAt(page1, "A failed mission cannot be retried. Accept a new one.", 560, by, 500);

        // ---- page 2: the controls ----
        var page2 = Page(panel);
        ay = HeadingAt(page2, "ON FOOT AND IN THE WATER", 0, 0);
        ay = KeyRow(page2, "W A S D", "Walk, swim", 0, ay + 4f);
        ay = KeyRow(page2, "Shift + W A S D", "Run, swim faster", 0, ay);
        ay = KeyRow(page2, "Space", "Jump, float up", 0, ay);
        ay = KeyRow(page2, "Mouse", "Look around", 0, ay);
        ay = KeyRow(page2, "Esc", "Pause menu and settings", 0, ay);

        by = HeadingAt(page2, "EQUIPMENT", 560, 0);
        by = KeyRow(page2, "Left click", "Fire, use the tool", 560, by + 4f);
        by = KeyRow(page2, "Right click", "Aim down the scope", 560, by);
        by = KeyRow(page2, "R", "Reload", 560, by);
        by = KeyRow(page2, "E", "Use the board, pick up", 560, by);
        by = BodyAt(page2, "Pause any time with Esc. Settings and the master volume live there.", 560, by + 18f, 500,
                    new Color(0.68f, 0.69f, 0.66f)) + 4f;

        // ---- page 3: the rules ----
        var page3 = Page(panel);
        ay = HeadingAt(page3, "YOU CAN", 0, 0);
        ay = BulletAt(page3, "Move around the map and approach the target species.", 0, ay, 500);
        ay = BulletAt(page3, "Use your equipment to capture them.", 0, ay, 500);
        ay = BulletAt(page3, "Accept a mission, pause with Esc, and upgrade your character.", 0, ay, 500);
        ay = BulletAt(page3, "Keep catching animals after the goal is met while time remains.", 0, ay, 500);
        ay = HeadingAt(page3, "MISTAKES COST YOU", 0, ay + 26f);
        ay = BulletAt(page3, "Red lionfish: run out of oxygen and you start losing health.", 0, ay, 500);
        ay = BulletAt(page3, "Land levels: run out of stamina and you must stop and rest.", 0, ay, 500);
        ay = BulletAt(page3, "Brown tree snake: get too close and it bites, taking health.", 0, ay, 500);

        by = HeadingAt(page3, "YOU CANNOT", 560, 0);
        by = BulletAt(page3, "Leave the designated mission area.", 560, by, 500);
        by = BulletAt(page3, "Leave the office until you have accepted a mission.", 560, by, 500);
        by = HeadingAt(page3, "WINNING AND LOSING", 560, by + 26f);
        by = BulletAt(page3, "Win by finishing the mission inside the time limit.", 560, by, 500);
        by = BulletAt(page3, "Lose if too few animals are caught, or your health reaches zero.", 560, by, 500);
        by = BulletAt(page3, "A loss pays nothing, and there is no retry: take a new mission.", 560, by, 500);

        // ---- footer: the unlock ----
        var hint = Label(panel, "Hint", "Open all three tabs to unlock Play.", 20,
                         new Vector2(0, -292), new Vector2(900, 32), new Color(0.80f, 0.70f, 0.48f), false, false);
        var gotIt = PrimaryButton(panel, "GotItButton", "GOT IT  —  UNLOCK PLAY", new Vector2(-150, -342),
                                  new Vector2(430, 58), menu.GotIt);
        Item(panel, "BackButton", "Back", 34, new Vector2(806, -342), menu.ToggleHowTo);

        menu.howToPages = new[] { page1.gameObject, page2.gameObject, page3.gameObject };
        menu.howToTabs = tabs;
        menu.howToTabLabels = tabLabels;
        menu.gotItButton = gotIt;
        menu.howToHint = hint;

        root.SetActive(false);
        return root;
    }

    // the area a tab's text lives in, hung from the top-left of the panel
    static RectTransform Page(RectTransform panel)
    {
        var go = new GameObject("Page", typeof(RectTransform));
        go.transform.SetParent(panel, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(1080, 470);
        r.anchoredPosition = new Vector2(0, -8);
        return r;
    }

    // These place text one under the other and return the y the next line should start
    // at. Text.preferredHeight is the font's own measurement of the wrapped block, so a
    // bullet that runs onto two lines pushes the next one down instead of overlapping it.

    static float HeadingAt(RectTransform page, string text, float x, float y)
    {
        var t = PText(page, "H_" + text, text, x, y, 520, 22, Gold, true);
        var r = UI("Rule_" + text, page, Vector2.zero, new Vector2(54, 2));
        r.anchorMin = r.anchorMax = new Vector2(0, 1);
        r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, -(y + 28));
        r.gameObject.AddComponent<Image>().color = new Color(1.00f, 0.84f, 0.36f, 0.45f);
        return y + 42f;
    }

    static float BodyAt(RectTransform page, string text, float x, float y, float width, Color? colour = null)
    {
        var t = PText(page, "P", text, x, y, width, 20, colour ?? Cream, false);
        t.lineSpacing = 1.25f;
        return y + t.preferredHeight + 8f;
    }

    static float BulletAt(RectTransform page, string text, float x, float y, float width)
    {
        PText(page, "Dot", "•", x, y, 20, 20, Amber, true);
        var t = PText(page, "B", text, x + 22, y, width - 22, 20, Cream, false);
        t.lineSpacing = 1.22f;
        return y + Mathf.Max(t.preferredHeight, 24f) + 8f;
    }

    static float KeyRow(RectTransform page, string key, string action, float x, float y)
    {
        var k = PText(page, "K_" + key, key, x, y, 190, 21, Gold, true);
        k.alignment = TextAnchor.UpperRight;
        PText(page, "A_" + action, action, x + 210, y, 320, 21, Cream, false);
        return y + 44f;
    }

    // a label hung from the top-left of a page, wrapping inside its width
    static Text PText(RectTransform page, string name, string text, float x, float y, float width,
                      int size, Color c, bool bold)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(page, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
        r.pivot = new Vector2(0f, 1f);
        r.sizeDelta = new Vector2(width, 10);
        r.anchoredPosition = new Vector2(x, -y);
        var t = go.AddComponent<Text>();
        t.text = text; t.font = font; t.fontSize = size; t.color = c;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = TextAnchor.UpperLeft;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Button BareTab(Transform parent, string name, string text, Vector2 pos)
    {
        var r = UI(name, parent, pos, new Vector2(280, 46));
        var hit = r.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        var b = r.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = hit;

        var label = Label(r, "Label", text, 26, Vector2.zero, new Vector2(280, 46), GoldDim, true, false);
        return b;
    }

    static Button PrimaryButton(Transform parent, string name, string text, Vector2 pos, Vector2 size,
                                UnityEngine.Events.UnityAction action)
    {
        var r = UI(name, parent, pos, size);
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = rounded; img.type = Image.Type.Sliced;
        img.color = Gold;

        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var colors = b.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.97f, 0.86f);
        colors.pressedColor = new Color(0.86f, 0.76f, 0.54f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.35f);
        colors.fadeDuration = 0.12f;
        b.colors = colors;
        UnityEventTools.AddPersistentListener(b.onClick, action);

        var label = Label(r, "Label", text, 22, Vector2.zero, size, new Color(0.09f, 0.10f, 0.11f), true, false);
        return b;
    }

    // ---------- credits ----------

    static readonly string CreditsBody =
        "DANGER? MORE LIKE, IN DANGER!\n" +
        "An educational game about invasive species\n\n" +
        "GROUP 2\n" +
        "Cheng Tze Hao  ·  Koo Jie Sheng\n" +
        "Yan Kyar Shan  ·  Tan Guan Jie\n\n" +
        "Built with Unity 6 and the Universal Render Pipeline\n" +
        "First- and third-person controllers from Unity Starter Assets";

    static GameObject MakeCreditsPanel(Transform parent, UnityEngine.Events.UnityAction close)
    {
        RectTransform panel;
        var root = Overlay("CreditsPanel", parent, out panel);
        PanelHeading(panel, "CREDITS", 330);

        var t = Label(panel, "Body", CreditsBody, 24, new Vector2(0, 30), new Vector2(960, 400), Cream, false, false);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.35f;

        var back = Item(panel, "BackButton", "Back", 34, new Vector2(0, -300), close);
        root.SetActive(false);
        return root;
    }

    // ---------- options ----------

    static GameObject MakeOptionsPanel(Transform parent, MainMenu menu)
    {
        RectTransform panel;
        var root = Overlay("OptionsPanel", parent, out panel);
        PanelHeading(panel, "OPTIONS", 330);

        var volLabel = Label(panel, "VolumeLabel", "Master volume", 26, new Vector2(-360, 130), new Vector2(280, 40), Cream, false, false);
        volLabel.alignment = TextAnchor.MiddleLeft;
        var slider = MakeSlider(panel, new Vector2(0, 130), new Vector2(430, 30));
        var value = Label(panel, "VolumeValue", "100%", 24, new Vector2(390, 130), new Vector2(140, 40), Gold, true, false);

        var fsLabel = Label(panel, "FullscreenLabel", "Fullscreen", 26, new Vector2(-360, 40), new Vector2(280, 40), Cream, false, false);
        fsLabel.alignment = TextAnchor.MiddleLeft;
        var toggle = MakeToggle(panel, new Vector2(372, 40));

        var note = Label(panel, "MusicNote", "The menu music follows the master volume.", 20,
                         new Vector2(0, -60), new Vector2(900, 30), Muted, false, false);


        Item(panel, "BackButton", "Back", 34, new Vector2(0, -300), menu.ToggleOptions);
        root.SetActive(false);
        return root;
    }

    static Slider MakeSlider(Transform parent, Vector2 pos, Vector2 size)
    {
        var r = UI("VolumeSlider", parent, pos, size);
        var slider = r.gameObject.AddComponent<Slider>();

        // A slider drives the anchors of fillRect and handleRect itself, so the parts
        // have to be laid out the way Unity's own slider is: full-width bands with the
        // fill and the handle living inside inset areas.
        var bg = Band("Background", r, 0f, 0.5f, 1f, 0.5f, new Vector2(0, -7), new Vector2(0, 7));
        var bgi = bg.gameObject.AddComponent<Image>();
        bgi.sprite = rounded; bgi.type = Image.Type.Sliced; bgi.color = new Color(0.04f, 0.10f, 0.11f);

        var fillArea = Band("Fill Area", r, 0f, 0.5f, 1f, 0.5f, new Vector2(9, -5), new Vector2(-9, 5));
        var fill = Band("Fill", fillArea, 0f, 0f, 1f, 1f, Vector2.zero, Vector2.zero);
        var fi = fill.gameObject.AddComponent<Image>();
        fi.sprite = rounded; fi.type = Image.Type.Sliced; fi.color = new Color(0.24f, 0.62f, 0.56f);

        var handleArea = Band("Handle Slide Area", r, 0f, 0f, 1f, 1f, new Vector2(12, 0), new Vector2(-12, 0));
        var handle = Band("Handle", handleArea, 0.5f, 0f, 0.5f, 1f, Vector2.zero, Vector2.zero);
        handle.sizeDelta = new Vector2(26, 0);
        var hi = handle.gameObject.AddComponent<Image>();
        hi.sprite = rounded; hi.type = Image.Type.Sliced; hi.color = Gold;
        AddShadow(handle.gameObject, new Color(0, 0, 0, 0.45f), new Vector2(0, -3));

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = hi;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
        return slider;
    }

    static Toggle MakeToggle(Transform parent, Vector2 pos)
    {
        var r = UI("FullscreenToggle", parent, pos, new Vector2(46, 46));
        var bg = r.gameObject.AddComponent<Image>();
        bg.sprite = rounded; bg.type = Image.Type.Sliced; bg.color = new Color(0.04f, 0.10f, 0.11f);

        var check = UI("Checkmark", r, Vector2.zero, new Vector2(36, 36));
        var ci = check.gameObject.AddComponent<Image>();
        ci.sprite = tickSprite; ci.color = Gold;

        var t = r.gameObject.AddComponent<Toggle>();
        t.targetGraphic = bg;
        t.graphic = ci;
        t.isOn = true;
        return t;
    }

    // ---------- generated pictures ----------

    // White rounded rectangle (9-sliced): buttons, panels, slider parts, frames
    static Sprite MakeRounded()
    {
        const int S = 64; const float R = 22f;
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(R - d + 0.5f);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        var s = SaveSprite("Assets/UI/RoundedRect.png", tex, new Vector4(R, R, R, R));
        Object.DestroyImmediate(tex);
        return s;
    }

    // White tick, so the toggle can tint it.
    static Sprite MakeTick()
    {
        const int S = 64; const float T = 5.5f;
        var a = new Vector2(15, 33);
        var b = new Vector2(27, 19);
        var c = new Vector2(50, 46);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(SegDist(p, a, b), SegDist(p, b, c)) - T;
                float al = Mathf.Clamp01(0.5f - d);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(al * 255));
            }
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        var sp = SaveSprite("Assets/UI/Tick.png", tex, Vector4.zero);
        Object.DestroyImmediate(tex);
        return sp;
    }

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    static Sprite SaveSprite(string path, Texture2D tex, Vector4 border)
    {
        string full = Path.Combine(Directory.GetCurrentDirectory(), path);
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllBytes(full, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spriteBorder = border;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsShape = false;
        imp.SetTextureSettings(settings);
        imp.spriteBorder = border;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = 2048;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- UI helpers ----------

    static Font LoadFont()
    {
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 24);
        return f;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    static RectTransform UI(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        return r;
    }

    static RectTransform Band(string name, Transform parent, float xMin, float yMin, float xMax, float yMax,
                              Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(xMin, yMin);
        r.anchorMax = new Vector2(xMax, yMax);
        r.offsetMin = offsetMin;
        r.offsetMax = offsetMax;
        return r;
    }

    static Text Label(Transform parent, string name, string text, int size, Vector2 pos, Vector2 sz,
                      Color c, bool bold, bool bestFit)
    {
        var r = UI(name, parent, pos, sz);
        var t = r.gameObject.AddComponent<Text>();
        t.text = text; t.font = font; t.fontSize = size; t.color = c;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (bestFit)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 40;
            t.resizeTextMaxSize = size;
        }
        return t;
    }

    static Text LabelLeft(Transform parent, string name, string text, int size, Vector2 pos, Vector2 sz,
                          Color c, bool bold)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
        r.pivot = new Vector2(0f, 0.5f);
        r.sizeDelta = sz;
        r.anchoredPosition = pos;
        var t = go.AddComponent<Text>();
        t.text = text; t.font = font; t.fontSize = size; t.color = c;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = TextAnchor.MiddleLeft;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static RawImage RainSheet(Transform parent, string name, Texture2D tex, Vector2 tiles, float alpha)
    {
        var r = Stretch(name, parent);
        var raw = r.gameObject.AddComponent<RawImage>();
        raw.texture = tex;
        raw.uvRect = new Rect(0f, 0f, tiles.x, tiles.y);
        raw.color = new Color(1f, 1f, 1f, alpha);
        raw.raycastTarget = false;
        return raw;
    }

    static void AddShadow(GameObject g, Color c, Vector2 dist)
    {
        var s = g.AddComponent<Shadow>();
        s.effectColor = c; s.effectDistance = dist;
    }

    // A menu entry: bare text, a marker that lights up on hover, and an invisible box
    // behind it so the pointer has something to hit.
    static Button Item(Transform parent, string name, string text, int fontSize, Vector2 pos,
                       UnityEngine.Events.UnityAction action)
    {
        var size = new Vector2(520, 68);
        var anchor = new Vector2(0f, 0.5f);

        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = anchor;
        r.sizeDelta = size;
        r.anchoredPosition = pos;

        var hit = go.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);

        var b = go.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = hit;
        UnityEventTools.AddPersistentListener(b.onClick, action);

        var labelGO = new GameObject("Label", typeof(RectTransform));
        labelGO.transform.SetParent(go.transform, false);
        var lr = labelGO.GetComponent<RectTransform>();
        lr.anchorMin = lr.anchorMax = new Vector2(0f, 0.5f);
        lr.pivot = lr.anchorMin;
        lr.sizeDelta = size;
        lr.anchoredPosition = new Vector2(46f, 0f);
        var t = labelGO.AddComponent<Text>();
        t.text = text; t.font = font; t.fontSize = fontSize; t.color = Cream;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleLeft;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        AddShadow(labelGO, new Color(0, 0, 0, 0.65f), new Vector2(3, -3));

        var markerGO = new GameObject("Marker", typeof(RectTransform));
        markerGO.transform.SetParent(go.transform, false);
        var mr = markerGO.GetComponent<RectTransform>();
        mr.anchorMin = mr.anchorMax = new Vector2(0f, 0.5f);
        mr.pivot = new Vector2(0f, 0.5f);
        mr.sizeDelta = new Vector2(5, 30);
        mr.anchoredPosition = new Vector2(18f, 0f);
        var mi = markerGO.AddComponent<Image>();
        mi.color = new Color(1f, 0.80f, 0.46f, 0f);
        mi.raycastTarget = false;

        var fx = go.AddComponent<MenuItemFx>();
        fx.label = t;
        fx.marker = mi;
        fx.restColor = Ivory;
        fx.hotColor = Amber;

        return b;
    }
}
