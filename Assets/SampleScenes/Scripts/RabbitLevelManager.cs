using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Rabbit hunting: the rifle kills rabbits, E picks up a dead rabbit.
// 已接入 MissionDataScript:计数、倒计时、胜利/失败(不绘制 GUI)
public class RabbitLevelManager : MonoBehaviour
{
    public InGameControlsUIManagerScript igc;
    public Transform player;
    public Rifle22 rifle;
    public ParticleSystem hitFx, catchFx;
    public float pickupDistance = 3f;

    [Header("UI")]
    [SerializeField] GameObject pickupHint;      // "Press E to pick up the rabbit"
    [SerializeField] float hintRaiseY = 80f;     

    [Header("Mission Result")]
    public UnityEvent onMissionSuccess;
    public UnityEvent onMissionFail;

    RabbitAI nearDead;
    bool missionEnded;

    void Start()
    {
        MissionDataScript.ResetProgress();
        Time.timeScale = 1f;
        if (player == null) { var p = GameObject.FindWithTag("Player"); if (p != null) player = p.transform; }

        if (pickupHint != null)
        {
            var rt = pickupHint.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition += new Vector2(0f, hintRaiseY);
            pickupHint.SetActive(false);
        }

        if (MissionDataScript.timeLimit <= 0f) MissionDataScript.timeLimit = 180f;
        if (MissionDataScript.requiredAmount <= 0) MissionDataScript.requiredAmount = 1;
        missionEnded = false;
    }

    static bool PressedE()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    void SetHint(bool show)
    {
        if (pickupHint != null && pickupHint.activeSelf != show)
            pickupHint.SetActive(show);
    }

    void Update()
    {
        if (player == null || missionEnded) return;
        if (MissionDataScript.isPause)
        {
            SetHint(false);
            return;
        }

        MissionDataScript.RemainingTime(MissionDataScript.timeLeft - Time.deltaTime);
        if (MissionDataScript.timeLeft <= 0f)
        {
            MissionDataScript.RemainingTime(0f);
            EndMission(false);
            return;
        }

        nearDead = null;
        float best = pickupDistance * pickupDistance;
        foreach (var r in RabbitAI.All)
        {
            if (!r.IsDead) continue;
            Vector3 d = r.transform.position - player.position; d.y = 0;
            if (d.sqrMagnitude < best) { best = d.sqrMagnitude; nearDead = r; }
        }

        SetHint(nearDead != null);

        if (nearDead != null && PressedE()) Pickup(nearDead);
    }

    public void RabbitHit(RabbitAI r, Vector3 point)
    {
        if (missionEnded) return;
        r.Die();
        if (hitFx != null) { hitFx.transform.position = point; hitFx.Emit(30); }
    }

    void Pickup(RabbitAI r)
    {
        MissionDataScript.CollectedOne();
        igc.SetTargetCaughtText(MissionDataScript.amountCollected);

        if (catchFx != null) { catchFx.transform.position = r.transform.position + Vector3.up * 0.3f; catchFx.Emit(40); }
        Destroy(r.gameObject);
        nearDead = null;
        SetHint(false);

        if (MissionDataScript.amountCollected >= MissionDataScript.requiredAmount)
            EndMission(true);
    }

    void EndMission(bool win)
    {
        if (missionEnded) return;
        missionEnded = true;
        nearDead = null;
        SetHint(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (win)
        {
            MissionDataScript.WinMission(); 
            onMissionSuccess?.Invoke();
        }
        else
        {
            MissionDataScript.FailMission();
            onMissionFail?.Invoke();
        }
    }
}