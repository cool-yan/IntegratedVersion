using UnityEngine;

public class MissionGeneratorScript : MonoBehaviour
{
    public int playerLevel = 0;

    public MissionPaperScript[] missionPaper;
    public void Awake()
    {
        playerLevel = MissionDataScript.playerData.level;
    }
    public void GenerateMission(MissionPaperScript paper, AnimalType animal) 
    {
        switch (animal) 
        {
            case AnimalType.AppleSnail:
                paper.animalInfo = "Animal:Apple Snail\nCan Attack?: No\nSpeed: Slow \nDifficulty: 1/5";
                if (playerLevel < 5) 
                {
                    paper.requiredAmount = Random.Range(10, 18);
                    paper.timeLimit = 5.0f;
                    paper.experienceReward = Random.Range(10, 18);
                    
                }
                else if (playerLevel < 10)
                {
                    paper.requiredAmount = Random.Range(20, 28);
                    paper.timeLimit = 4.0f;
                    paper.experienceReward = Random.Range(15, 20);

                }
                else if (playerLevel >= 10)
                {
                    paper.requiredAmount = Random.Range(30, 38);
                    paper.timeLimit = 4.0f;
                    paper.experienceReward = Random.Range(20, 25);
                }
                else
                {
                    paper.requiredAmount = 0;
                    paper.timeLimit = 0;
                    paper.experienceReward = 0;
                    Debug.Log(playerLevel);
                }
                break;

        case AnimalType.EuropeanRabbit:
                paper.animalInfo = "Animal:European Rabbit\nCan Attack?: No\nSpeed: Fast \nDifficulty: 2/5";
                if (playerLevel >= 0 && playerLevel < 5)
                {
                    paper.requiredAmount = Random.Range(5, 9);
                    paper.timeLimit = 5.0f;
                    paper.experienceReward = Random.Range(12, 18);
                }
                else if (playerLevel < 10)
                {
                    paper.requiredAmount = Random.Range(10, 14);
                    paper.timeLimit = 4.0f;
                    paper.experienceReward = Random.Range(18, 25);
                }
                else if (playerLevel >= 10)
                {
                    paper.requiredAmount = Random.Range(15, 24);
                    paper.timeLimit = 3.0f;
                    paper.experienceReward = Random.Range(25, 28);
                }
                else 
                {
                    paper.requiredAmount = 0;
                    paper.timeLimit = 0;
                    paper.experienceReward = 0;
                }
                break;
            case AnimalType.BrownTreeSnake:
                paper.animalInfo = "Animal:Brown Tree Snake\nCan Attack?: Yes\nSpeed: Medium \nDifficulty: 3/5";
                if (playerLevel >= 5 && playerLevel < 10)
                {
                    paper.requiredAmount = Random.Range(15, 19);
                    paper.timeLimit = 4.0f;
                    paper.experienceReward = Random.Range(20, 25);
                }
                else if (playerLevel >= 10)
                {
                    paper.requiredAmount = Random.Range(20, 24);
                    paper.timeLimit = 3.0f;
                    paper.experienceReward = Random.Range(25, 30);
                }
                else
                {
                    paper.requiredAmount = 0;
                    paper.timeLimit = 0;
                    paper.experienceReward = 0;
                }
                break;
            case AnimalType.Lionfish:
                paper.animalInfo = "Animal:Lion Fish\nCan Attack?: Yes \nSpeed: Medium \nDifficulty: 4/5";
                if (playerLevel >= 10)
                {
                    paper.requiredAmount = Random.Range(15, 19);
                    paper.timeLimit = 4.0f;
                    paper.experienceReward = Random.Range(25, 30);
                }
                else
                {
                    paper.requiredAmount = 0;
                    paper.timeLimit = 0;
                    paper.experienceReward = 0;
                }
                break;
        }
    }

    public void GenerateAllMission() 
    {
        foreach (MissionPaperScript paper in missionPaper)
        {
            GenerateMission(paper, paper.animalType);
            paper.UpdateMissionText();
        }
    }
    void Start()
    {
        GenerateAllMission();
    }
}
