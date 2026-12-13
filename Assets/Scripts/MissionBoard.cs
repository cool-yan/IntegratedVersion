using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Put on the AssignmentBoard in the Office scene. Walk up to the board and press E
// to accept the assignment and load that species' level. Draws its own HUD prompt
// in the same plain style as RabbitLevelManager.
public class MissionBoard : MonoBehaviour
{
    public string missionName = "Rabbit";
    public string species = "European Rabbit";
    public string missionScene = "EuropeanRabbit";
    public Transform slot;
    public float interactDistance = 3f;

    Transform player;
    bool inRange;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        if (slot == null)
        {
            var s = transform.Find("MissionSlot_" + missionName);
            if (s != null) slot = s;
        }
    }

    static bool PressedE()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    void Update()
    {
        if (player == null) return;
        Vector3 target = slot != null ? slot.position : transform.position;
        Vector2 flat = new Vector2(player.position.x - target.x, player.position.z - target.z);
        inRange = flat.magnitude <= interactDistance;

        if (inRange && PressedE()) Accept();
    }

    void Accept()
    {
        if (!MainMenu.InBuild(missionScene))
        {
            Debug.LogWarning("MissionBoard: scene '" + missionScene + "' is not in Build Settings.");
            return;
        }
     
        LoadingManager.Instance.Load(5);
    }

    void OnGUI()
    {
        if (!inRange) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        float w = 620f, x = Screen.width / 2f - w / 2f, y = Screen.height - 130f;
        GUI.Box(new Rect(x, y, w, 46), "");
        GUI.Label(new Rect(x + 10, y + 6, w - 20, 34), "Press E to accept the " + species + " assignment", style);
    }
}
