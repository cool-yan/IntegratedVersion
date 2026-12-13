using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class InGameControlsUIManagerScript : MonoBehaviour
{


    public PlayerVitalsScript playerVitals;
    public GameTimer timer;
    public TMP_Text missionObjective;
    public TMP_Text targetCaught_txt;
    public FirstPersonController fpsController;
    public void Start()
    {

        timer.timeRemaining = MissionDataScript.timeLimit;
        playerVitals.maxHealth = MissionDataScript.playerData.GetHP();
        playerVitals.maxStamina = MissionDataScript.playerData.GetStamina();
        playerVitals.maxOxygen = MissionDataScript.playerData.GetOxygen();
        if(fpsController!=null){
            fpsController.MoveSpeed = MissionDataScript.playerData.GetSpeed();
            fpsController.SprintSpeed = fpsController.MoveSpeed * 1.5f;
        }
        missionObjective.text = MissionDataScript.missionObjective;
        SetTargetCaughtText(0);
    }

    public void SetObjective(string objective)
    {
        missionObjective.text = objective;
    }
    public void SetTargetCaughtText(int targetCaught)
    {
        targetCaught_txt.text = targetCaught + " / " + MissionDataScript.requiredAmount;
    }
    public void PauseTimer()
    {
        timer.isTimeRunning = false;
    }
}
