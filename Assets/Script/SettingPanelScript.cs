using UnityEngine;
using UnityEngine.InputSystem;
public class SettingPanelScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    enum Panel { 
        CONTROLS,
        AUDIO,
        ABOUT_US
    }
    public ControlResultPanelScript resultPanel;
    public Transform inGameControlPanel;
    public Transform player;
    public Transform settingCamera;

    public GameObject controlsPanel, audioPanel, aboutUsPanel;

    public Transform mainCamera;

    Panel currentPanel = Panel.CONTROLS;

    InputAction pauseAction;

    bool isPause = false;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    void OnEnable()
    {

        pauseAction = InputSystem.actions.FindAction("Pause");
        pauseAction.performed += Pause;
        pauseAction.Enable();
    }

    void OnDisable()
    {
        pauseAction.performed -= Pause;
        pauseAction.Disable();
    }

    public void Pause(InputAction.CallbackContext context)
    {
        if (MissionDataScript.isPause)
            return;
        TogglePause();
    }

    public void TogglePause()
    {
        if (!isPause)
        {
            OpenSettingPanel();
        }
        else
        {
            CloseSettingPanel();
        }
    }
    public void OpenSettingPanel()
    {
        player.gameObject.SetActive(false);
        inGameControlPanel.gameObject.SetActive(false);
        mainCamera.gameObject.SetActive(false);
        settingCamera.gameObject.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        isPause = true;
        MissionDataScript.isPause = isPause;
    }

    public void CloseSettingPanel()
    {
        mainCamera.gameObject.SetActive(true);
        settingCamera.gameObject.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        player.gameObject.SetActive(true);
        inGameControlPanel.gameObject.SetActive(true);
        isPause = false;
        MissionDataScript.isPause = isPause;
    }


    public void OnControlsBtnClicked()
    {
        currentPanel = Panel.CONTROLS;
        UpdateSettingPanel();
    }
    public void OnAudioBtnClicked()
    {
        currentPanel = Panel.AUDIO;
        UpdateSettingPanel();
    }
    public void OnAboutUsBtnClicked()
    {
        currentPanel = Panel.ABOUT_US;
        UpdateSettingPanel();
    }

    public void OnBackBtnClicked()
    {
        TogglePause();
    }

    public void OnQuitBtnClicked()
    {
        CloseSettingPanel();
        resultPanel.OpenFailPanel();
    }

    public void UpdateSettingPanel() {
        switch (currentPanel)
        {
            case Panel.CONTROLS:
                controlsPanel.SetActive(true);
                audioPanel.SetActive(false);
                aboutUsPanel.SetActive(false);
                break;
            case Panel.AUDIO:
                controlsPanel.SetActive(false);
                audioPanel.SetActive(true);
                aboutUsPanel.SetActive(false);
                break;
            case Panel.ABOUT_US:
                controlsPanel.SetActive(false);
                audioPanel.SetActive(false);
                aboutUsPanel.SetActive(true);
                break;
        }
    }

}
