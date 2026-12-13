using System.Collections;
using UnityEngine;

public class GameManagerScript : MonoBehaviour
{
    public static int targetNeeded;

    public static float timeLimit;
    public static bool countChange;
    public static float playerHP;
    public static float stamina;
    public static float playerMovingSpeed;

    public ControlResultPanelScript crps;
    public InGameControlsUIManagerScript igcs;
    public PlayerVitalsScript p_vtl;

    public static GameManagerScript Instance;
    [SerializeField] ParticleSystem loseParticle;
    [SerializeField] ParticleSystem loseParticle2;
    [SerializeField] ParticleSystem winParticle;

    [SerializeField] AudioSource winPlaySound;
    [SerializeField] AudioSource losePlaySound;
    [SerializeField] AudioClip winSound;
    [SerializeField] AudioClip loseSound;
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        targetNeeded = MissionDataScript.requiredAmount;
        timeLimit = MissionDataScript.timeLimit;
        playerHP = MissionDataScript.playerData.GetHP();
        stamina = MissionDataScript.playerData.GetStamina();
        playerMovingSpeed = MissionDataScript.playerData.GetSpeed();
    }
    private void Update()
    {
        if (countChange)
        {
            countChange = false;
            igcs.SetTargetCaughtText(MissionDataScript.amountCollected);
            if (MissionDataScript.amountCollected == MissionDataScript.requiredAmount)
            {
                Win();
            } 
        }
               
    }

    public static void CollectedASnake()
    {
        MissionDataScript.CollectedOne();
        countChange = true;
    }

    public void Win() {
        winParticle.Play();
        winPlaySound.PlayOneShot(winSound);
        StartCoroutine(WinLoseEffect("Win"));
        
    }
    public void Fail()
    {
        loseParticle.Play();
        loseParticle2.Play();
        losePlaySound.PlayOneShot(loseSound);
        StartCoroutine(WinLoseEffect("Lost"));
       
    }
    public void AttackPlayer(float demage)
    {
        Debug.Log("player get "+demage+" points demage.");
        playerHP -=demage;
        p_vtl.TakeDamage(demage);
        p_vtl.healthRegenDelay = timeLimit;
    }
    IEnumerator WinLoseEffect(string result) 
    {
        yield return new WaitForSeconds(2f);
        winPlaySound.Stop();
        losePlaySound.Stop();
        if (result == "Win")
        {
            crps.OpenWinPanel();
        }
        else if(result == "Lost")
        {
            crps.OpenFailPanel();
        }
    }
}
