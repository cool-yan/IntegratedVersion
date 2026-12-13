using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class GoldenAppleSnailGameManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    float timeLimited, timeLeft;

    public int targetNeeded = 10;
    public Transform snailPrefab;
    public Vector2[] boundary;

    public Transform[] paddyField;
    public int targetCollected;
    public InGameControlsUIManagerScript igc_cs;

    public Transform[] snails;

    public ControlResultPanelScript resultPanel;


    float playerHP, stamina, playerMovingSpeed;


    void Start()
    {
        InputAction attack = InputSystem.actions.FindAction("Attack");
        attack.Enable();
        //read mission detail from MissionDataScript
        targetNeeded = MissionDataScript.requiredAmount;
        timeLimited = MissionDataScript.timeLimit;
        timeLeft = timeLimited;
        MissionDataScript.isPause = false;
        Debug.Log(targetNeeded + " " + timeLimited);

        igc_cs.SetTargetCaughtText(0);
        snails = new Transform[(int)(((float)targetNeeded) * 1.5)];

        for (int i = 0; i < snails.Length; i++) { 
            int field = Random.Range(0, paddyField.Length);
            int posX = (int) Random.Range(0, boundary[field].x);
            int posZ = (int) Random.Range(0, boundary[field].y);
            Transform t = Instantiate(snailPrefab, new Vector3(posX + paddyField[field].position.x, paddyField[field].position.y, posZ + paddyField[field].position.z), paddyField[field].rotation, paddyField[field]);
            snails[i] = t;
        }
    }


    // Update is called once per frame
    private void Update()
    {
        if (MissionDataScript.isPause)
        {
            return;
        }
        timeLeft -= Time.deltaTime;
        if (targetCollected >= targetNeeded)
        {
            Win();
        }
        else if (timeLeft <= 0)
        {
            Fail();
        }

    }
    public void CatchTarget(int count) {
        targetCollected += count;
        MissionDataScript.CollectedOne();
        igc_cs.SetTargetCaughtText(targetCollected);
    }


    public void Win() {
        MissionDataScript.isPause = true;
        MissionDataScript.timeLeft = timeLeft;
        resultPanel.OpenWinPanel();
        MissionDataScript.WinMission();
    }
    public void Fail()
    {
        MissionDataScript.isPause = true;
        MissionDataScript.timeLeft = 0;
        resultPanel.OpenFailPanel();
        MissionDataScript.FailMission();
    }
}
