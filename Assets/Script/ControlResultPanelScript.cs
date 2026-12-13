using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ControlResultPanelScript : MonoBehaviour
{

    public AudioClip winClip;
    public AudioClip failClip;

    public AudioSource audioSource;
    public Canvas IGC;
    public MonoBehaviour[] playerScript;
    public Transform winPanel;
    public Transform failPanel;
    public TextMeshProUGUI[] winText;
    public TextMeshProUGUI[] failText;
    public Slider expBar;

    private void Awake()
    {
        audioSource = gameObject.GetComponent<AudioSource>();
    }

    // Update is called once per frame
    public void OpenWinPanel()
    {
        if (audioSource != null) audioSource.PlayOneShot(winClip);
        winPanel.gameObject.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        foreach (MonoBehaviour s in playerScript)
        {
            if (s == null)
                continue;
            s.enabled = false;
        }
        int minLeft = (int)MissionDataScript.timeLeft / 60;
        int secLeft = (int)MissionDataScript.timeLeft % 60;
        MissionDataScript.WinMission();
        winText[0].text = MissionDataScript.amountCollected + " / " + MissionDataScript.requiredAmount;
        winText[1].text = minLeft + ":" + secLeft;
        winText[2].text = "Level " + MissionDataScript.playerData.level;
        winText[3].text = "Exp " + MissionDataScript.playerData.currentExp + "/" + MissionDataScript.GetLevelUpExp();
        expBar.value = MissionDataScript.playerData.currentExp / MissionDataScript.GetLevelUpExp();


    }
    public void OpenFailPanel()
    {
        if (audioSource != null) audioSource.PlayOneShot(failClip);
        failPanel.gameObject.SetActive(true);
        Cursor.lockState = CursorLockMode.None; 
        Cursor.visible = true;
        foreach (MonoBehaviour s in playerScript)
        {
            if (s == null)
                continue;
            s.enabled = false;
        }
        int minLeft = (int)MissionDataScript.timeLeft / 60;
        int secLeft = (int)MissionDataScript.timeLeft % 60;

        failText[0].text = MissionDataScript.amountCollected + " / " + MissionDataScript.requiredAmount;
        failText[1].text = minLeft + ":" + secLeft;
        IGC.gameObject.GetComponent<InGameControlsUIManagerScript>().PauseTimer();
    }

    public void Retry() {
        MissionDataScript.isPause = false;
        MissionDataScript.timeLeft = MissionDataScript.timeLimit;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoBackOffice() {
        LoadingManager.Instance.Load(1);
        MissionDataScript.amountCollected = 0;
        IGC.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }
}


