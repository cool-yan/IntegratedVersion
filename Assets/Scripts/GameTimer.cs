using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class GameTimer : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public static GameTimer instance;

    public float timeRemaining = 300f; // seconds
    //public float timePassed = 0;
    public bool isTimeRunning = false;
    public TextMeshProUGUI timerText;
    public Color normalColor;
    public Color warningColor;
    public float warningthreshold = 30f;

    public SpearRaycastScript srs;

    public UnityEvent timeExpired;

    private bool isTimeUp = false;

    void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    void Start()
    {
        isTimeRunning = true;
        if(timerText != null)
        {
            timerText.color = normalColor;
        }
        UpdateTimerDisplay(timeRemaining);
    }

    public void PauseTimer()
    {
        isTimeRunning = !isTimeRunning;
    }
    public void UpdateMissionLeftTimer() {
        MissionDataScript.timeLeft = timeRemaining;
    }
    // Update is called once per frame
    void Update()
    {
        if (!isTimeRunning)
            return;
        if(timeRemaining > 0)
        {
            isTimeRunning = true;
            timeRemaining -= Time.deltaTime;
            UpdateMissionLeftTimer();
            if (timeRemaining <= warningthreshold)
            {
                timerText.color = warningColor;
            }
            UpdateTimerDisplay(Mathf.Max(0f, timeRemaining));
        }
        else
        {
            timeRemaining = 0f;
            isTimeRunning = false;
            isTimeUp = true;
            UpdateTimerDisplay(0f);
            UpdateMissionLeftTimer();
            if(srs!=null)
                MissionDataScript.amountCollected = srs.targetGoal;
            timeExpired?.Invoke();
        }
    }
    void UpdateTimerDisplay(float timeToDisplay)
    {
        int minutes = Mathf.FloorToInt(timeToDisplay / 60f);
        int seconds = Mathf.FloorToInt(timeToDisplay % 60f);

        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }
}
