using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
public class EnlargeMissionScript : MonoBehaviour
{

    [SerializeField] GameObject ingameControlUI;
    [SerializeField] GameObject mission;

    [SerializeField] RawImage missionImage;
    [SerializeField] RawImage missionMap;

    [SerializeField] TextMeshProUGUI missionInfo;
    [SerializeField] TextMeshProUGUI animalDesc;
    Animator animator;
    [SerializeField] ShowUIScript showUIScript;
    [SerializeField] MonoBehaviour playerMovement;
    [SerializeField] GameObject interactionHint;
    [SerializeField] GameObject background;
    [SerializeField] TextMeshProUGUI acceptButtonText;
    [SerializeField] Image acceptButtonImage;
    [SerializeField] Sprite acceptSprite;
    [SerializeField] Sprite cancelSprite;

    private bool isAccept = false;
    private string animal;
    private int amount;
    private float time;
    private int experience;
   
    void Awake() 
    {
        mission = transform.Find("MissionUI").gameObject;
        missionImage = transform.Find("MissionUI/Image").GetComponent<RawImage>();
        missionMap = transform.Find("MissionUI/Map").GetComponent<RawImage>();
        missionInfo = transform.Find("MissionUI/Mission Text").GetComponent<TextMeshProUGUI>();
        animalDesc = transform.Find("MissionUI/Target Information").GetComponent<TextMeshProUGUI>();
        animator = mission.GetComponent<Animator>();
    }

    void Start()
    {
        mission.SetActive(false);
        background.SetActive(false);
    }

    public void ShowMission(Sprite animalImage, Sprite map, string missionInformation, string animalDescription,AnimalType animalType,int requiredAmount,float timeLimit,int experienceReward) 
    {
        animal = animalType.ToString();
        amount = requiredAmount;
        time = timeLimit;
        experience = experienceReward;
        missionImage.texture = animalImage.texture;
        missionMap.texture = map.texture;
        missionInfo.text = missionInformation;
        animalDesc.text = animalDescription;
        showUIScript.hideUI();
        interactionHint.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ingameControlUI.SetActive(false);
        playerMovement.enabled = false;
        mission.SetActive(true);
        background.SetActive(true);
    }

    public void CloseMission()
    {
        animator.SetTrigger("Close");
        StartCoroutine(CloseAnimation());

    }

    public void ClickAcceptButton()
    {
        if (!isAccept)
        {
            isAccept = true;
            acceptButtonImage.sprite = cancelSprite;

            MissionDataScript.hasAcceptedMission = true;
            MissionDataScript.targetAnimal = animal;
            MissionDataScript.requiredAmount = amount;
            MissionDataScript.timeLimit = time*60;
            MissionDataScript.experienceReward = experience;
            MissionDataScript.missionObjective =   $"Objective:\nCatch {amount} {animal} in {time:0.#} minutes";
            acceptButtonText.text = "Cancel";
            Debug.Log(animal+" "+amount);
        }
        else 
        {
            isAccept = false;
            acceptButtonImage.sprite = acceptSprite;
            MissionDataScript.hasAcceptedMission = false;
            acceptButtonText.text = "Accept";
            MissionDataScript.targetAnimal = null;
            MissionDataScript.requiredAmount = 0;
            MissionDataScript.timeLimit = 0;
            MissionDataScript.experienceReward = 0;
        }
    }

    IEnumerator CloseAnimation()
    {
        yield return new WaitForSeconds(1);
        mission.SetActive(false);
        background.SetActive(false);
        mission.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        showUIScript.hideUI();
        ingameControlUI.SetActive(true);
    }
}
