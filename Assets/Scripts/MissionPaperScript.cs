using TMPro;
using UnityEngine;
using UnityEngine.UI;
[RequireComponent(typeof(TextMeshProUGUI))]
public class MissionPaperScript : MonoBehaviour
{

    public GameObject panel;
    public Button button;
    //UI Info
    public Sprite animalImage;
    public Sprite map;
    public TextMeshProUGUI infoText;
    public TextMeshProUGUI animalText;
    public string missionInformation;
    public string animalDescription;

    //Mission Related
    public AnimalType animalType;
    public int requiredAmount;
    public float timeLimit;
    public int experienceReward;

    public EnlargeMissionScript enlargeScript;

    public string animalInfo;
    void Awake() 
    {
        //put in awake bec missionGenerator need it in Start
        infoText = transform.Find("Mission Text").GetComponent<TextMeshProUGUI>();
        animalText = transform.Find("Target Information").GetComponent<TextMeshProUGUI>();
    }

    public void UpdateMissionText()
    {
        Debug.Log($"Animal type: {animalType}; info: '{animalInfo}'");
        infoText.text = "<align=\"center\"><b>Mission</b></align>\n" + "Target:"  + requiredAmount + "\nTime Limit: " + timeLimit + "\nExperience Reward: " + experienceReward;
        missionInformation = infoText.text;

        animalText.text = "<align=\"center\"><b>Animal Information</b></align>\n"  + animalInfo;
        animalDescription = animalText.text;
        button.interactable = requiredAmount != 0;
        if(panel!=null)
            panel.SetActive(requiredAmount == 0);
    }

    public void PassData()
    {
        Debug.Log("Mission Information: " + missionInformation);
        Debug.Log("Animal Description: " + animalDescription);
        enlargeScript.ShowMission(animalImage, map, missionInformation, animalDescription, animalType, requiredAmount, timeLimit, experienceReward);
    }
}
