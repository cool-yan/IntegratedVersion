using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// The front end: a title card that waits for Enter, then the menu proper. Play stays
// locked until the briefing has been read, and the chill loop runs underneath it all.
public class MainMenu : MonoBehaviour
{
    [Header("Debug Mode")]
    public int debugClicksNeeded = 10;
    int debugClicks;
    public DebuggerScript debuggerSc;
    public int sceneToStart = 1;
    public string gameScene = "Office";

    [Header("Title screen")]
    public GameObject titleScreen;
    public CanvasGroup titleGroup;
    public Text pressPrompt;

    [Header("Menu")]
    public CanvasGroup menuGroup;
    public Text messageText;
    public Text playLabel;
    public MenuItemFx playFx;
    public GameObject playLockChip;
    public Text playLockNote;

    [Header("Panels")]
    public GameObject howToPanel;
    public GameObject optionsPanel;
    public GameObject creditsPanel;

    [Header("How to play")]
    public GameObject[] howToPages;
    public Button[] howToTabs;
    public Text[] howToTabLabels;
    public Button gotItButton;
    public Text howToHint;

    // PlayerPrefs key: has the player worked through the briefing?
    public const string BriefingKey = "howToPlayRead";

    public static bool BriefingRead
    {
        get { return PlayerPrefs.GetInt(BriefingKey, 0) == 1; }
    }

    static readonly Color Cream = new Color(0.95f, 0.93f, 0.87f);
    static readonly Color Dim = new Color(0.62f, 0.61f, 0.57f);
    static readonly Color Gold = new Color(1.00f, 0.84f, 0.36f);
    static readonly Color GoldDim = new Color(0.55f, 0.50f, 0.36f);

    readonly bool[] seen = new bool[3];
    bool menuReady;
    bool transitioning;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
        GameSettings.Apply();

        if (messageText != null) messageText.text = "";
        ClosePanels();

        // The menu waits behind the title card.
        if (menuGroup != null)
        {
            menuGroup.alpha = 0f;
            menuGroup.blocksRaycasts = false;
            menuGroup.interactable = false;
        }
        if (titleGroup != null) titleGroup.alpha = 1f;
        if (titleScreen != null) titleScreen.SetActive(true);

        // Anyone who has already read the briefing does not have to do it again.
        if (BriefingRead) { seen[0] = seen[1] = seen[2] = true; }
        ShowHowToPage(0);
        RefreshPlayState();
    }

    void Update()
    {
        if (pressPrompt != null && titleScreen != null && titleScreen.activeSelf)
        {
            var c = pressPrompt.color;
            c.a = 0.55f + 0.42f * Mathf.Sin(Time.unscaledTime * 3.2f);
            pressPrompt.color = c;
        }

        if (!menuReady && !transitioning && titleScreen != null && titleScreen.activeSelf && ConfirmPressed())
            StartCoroutine(OpenMenu());
#if ENABLE_INPUT_SYSTEM
        
        if (creditsPanel != null && creditsPanel.activeSelf && debuggerSc != null && !debuggerSc.debugOn)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                debugClicks++;
                if (debugClicks >= debugClicksNeeded)
                {
                    debugClicks = 0;
                    ClosePanels();
                    debuggerSc.ShowPanel();
                    Say("Debug mode ON");
                }
            }
        }
#endif
    }

    // ----- getting from the title card into the menu -----

    IEnumerator OpenMenu()
    {
        transitioning = true;

        if (titleGroup != null)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                titleGroup.alpha = 1f - Mathf.Clamp01(t);
                yield return null;
            }
            titleGroup.alpha = 0f;
        }
        if (titleScreen != null) titleScreen.SetActive(false);

        if (menuGroup != null)
        {
            menuGroup.blocksRaycasts = true;
            menuGroup.interactable = true;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
            {
                menuGroup.alpha = Mathf.Clamp01(t);
                yield return null;
            }
            menuGroup.alpha = 1f;
        }

        menuReady = true;
        transitioning = false;
    }

    static bool ConfirmPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame
                           || kb.spaceKey.wasPressedThisFrame)) return true;
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
        var touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) return true;
        return false;
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
#endif
    }

    // ----- the menu -----

    public void Play()
    {
        if (!menuReady) return;

        if (!BriefingRead)
        {
            Say("Read How to Play first. It unlocks Play.");
            OpenHowTo();
            return;
        }
        if (!InBuild(gameScene))
        {
            Say("Scene '" + gameScene + "' is not in Build Settings. Use Tools > Add All Scenes To Build Settings.");
            return;
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (debuggerSc != null) debuggerSc.Apply();
        LoadingManager.Instance.Load(sceneToStart);
    }

    public void ToggleHowTo() { TogglePanel(howToPanel); if (howToPanel != null && howToPanel.activeSelf) ShowHowToPage(0); }
    public void ToggleOptions() { TogglePanel(optionsPanel); }
    public void ToggleCredits() { TogglePanel(creditsPanel); }

    // used when Play is pressed too early: open the briefing straight away
    public void OpenHowTo()
    {
        ClosePanels();
        if (howToPanel != null) howToPanel.SetActive(true);
        ShowHowToPage(0);
    }

    void TogglePanel(GameObject panel)
    {
        if (panel == null) return;
        bool wasOpen = panel.activeSelf;
        ClosePanels();
        if (!wasOpen) panel.SetActive(true);
        if (messageText != null && !wasOpen) messageText.text = "";
    }

    void ClosePanels()
    {
        if (howToPanel != null) howToPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        debugClicks = 0;
    }

    // ----- the briefing tabs -----

    public void ShowHowToPage(int index)
    {
        if (howToPages != null)
            for (int i = 0; i < howToPages.Length; i++)
                if (howToPages[i] != null) howToPages[i].SetActive(i == index);

        if (index >= 0 && index < seen.Length) seen[index] = true;

        if (howToTabLabels != null)
            for (int i = 0; i < howToTabLabels.Length; i++)
                if (howToTabLabels[i] != null)
                    howToTabLabels[i].color = i == index ? Gold : GoldDim;

        RefreshGotIt();
    }

    void RefreshGotIt()
    {
        bool all = seen[0] && seen[1] && seen[2];
        if (gotItButton != null) gotItButton.interactable = all;
        if (howToHint != null)
            howToHint.text = all ? "" : "Open all three tabs to unlock Play.";
    }

    // the button at the bottom of the briefing: this is what unlocks Play
    public void GotIt()
    {
        if (!(seen[0] && seen[1] && seen[2])) return;
        PlayerPrefs.SetInt(BriefingKey, 1);
        PlayerPrefs.Save();
        RefreshPlayState();
        ClosePanels();
        Say("Play unlocked. Head to the office and take a mission.");
    }

    void RefreshPlayState()
    {
        bool read = BriefingRead;
        if (playLockChip != null) playLockChip.SetActive(!read);
        if (playLockNote != null) playLockNote.gameObject.SetActive(!read);
        if (playLabel != null) playLabel.color = read ? Cream : Dim;
        if (playFx != null) playFx.restColor = read ? Cream : Dim;
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Application.CanStreamedLevelBeLoaded reports false in the editor even for scenes
    // that are in Build Settings, so ask Build Settings directly.
    public static bool InBuild(string sceneName)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            if (SceneUtility.GetScenePathByBuildIndex(i)
                    .EndsWith("/" + sceneName + ".unity", System.StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    void Say(string m) { if (messageText != null) messageText.text = m; }
}
