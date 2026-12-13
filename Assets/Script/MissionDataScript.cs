using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class MissionDataScript : MonoBehaviour
{

    public static MissionDataScript Instance;

    public static bool hasAcceptedMission;
    public static string missionObjective;
    public static string targetAnimal;
    public static int requiredAmount = 10;
    public static int amountCollected = 0;
    public static float timeLimit = 180;


    public static bool isPause = false;
    public static float timeLeft = 180;

    public static int experienceReward = 10;

    public static bool success = false;
    public static PlayerDataScript playerData = new PlayerDataScript();

    static string SavePath => Path.Combine(Application.persistentDataPath, "playerdata.json");

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;

        DontDestroyOnLoad(gameObject);

        LoadPlayerData(); 
    }

    void OnApplicationQuit()
    {
        SavePlayerData(); 
    }

    public static void SavePlayerData()
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(playerData, true));
        }
        catch (System.Exception e)
        {
            Debug.LogError("Fail for save data: " + e.Message);
        }
    }

    public static void LoadPlayerData()
    {
        try
        {
            if (File.Exists(SavePath))
            {
                var loaded = JsonUtility.FromJson<PlayerDataScript>(File.ReadAllText(SavePath));
                if (loaded != null) playerData = loaded;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("reading fail: " + e.Message);
        }
    }

    public static void DeletePlayerData()
    {
        if (File.Exists(SavePath)) File.Delete(SavePath);
        playerData = new PlayerDataScript();
    }
    // ===============

    public static float WinMission()
    {
        success = true;
        playerData.RewardExp(experienceReward);
        SavePlayerData();
        return experienceReward;
    }

    public static void FailMission()
    {
        success = false;
    }

    public static void CollectedOne()
    {
        amountCollected++;
    }

    public static void RemainingTime(float timeRemaining)
    {
        timeLeft = timeRemaining;
    }

    public static float GetLevelUpExp()
    {
        return (playerData.level / 5 + 1) * 100;
    }

    public static int GetSceneIndex()
    {
        switch (targetAnimal)
        {
            case nameof(AnimalType.AppleSnail): return 2; // PaddyField
            case nameof(AnimalType.EuropeanRabbit): return 3; // EuropeanRabbit
            case nameof(AnimalType.BrownTreeSnake): return 4; // BrownTreeSnake
            case nameof(AnimalType.Lionfish): return 5; // Island
            default:
                Debug.LogWarning("Unknow animal: " + targetAnimal);
                return -1;
        }
    }
   
    public static string GetAnimalName(int num)
    {
        switch (num)
        {
            case 2: 
                return nameof(AnimalType.AppleSnail);
            case 3:
                return nameof(AnimalType.EuropeanRabbit);
            case 4:
                return nameof(AnimalType.BrownTreeSnake);
            case 5:
                return nameof(AnimalType.Lionfish);
            default:return "Unknow animal: ";
        }
    }

    public static void ResetProgress()
    {
        amountCollected = 0;
        timeLeft = timeLimit;
        isPause = false;
        success = false;
    }
}