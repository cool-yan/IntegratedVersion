using UnityEngine;
using UnityEngine.InputSystem;

public class MissionDoorScript : MonoBehaviour
{
    [SerializeField] GameObject hintUI;           // "Press E to start mission"
    [SerializeField] string sceneName = "PaddyField";

    bool playerInside;                            
    InputAction interactAction;

    void OnEnable()
    {
        interactAction = InputSystem.actions.FindAction("Interact");
        interactAction.performed += OnInteract;
    }

    void OnDisable()
    {
        if (interactAction != null)
            interactAction.performed -= OnInteract; 
    }

    void Start()
    {
        if (hintUI != null) hintUI.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) playerInside = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) playerInside = false;
    }


    void OnInteract(InputAction.CallbackContext ctx)
    {
        if (!playerInside) return;                         
        if (!MissionDataScript.hasAcceptedMission || MissionDataScript.requiredAmount==0) return;  

        StartMission();
    }

    void StartMission()
    {
        playerInside = false;
        if (hintUI != null) hintUI.SetActive(false);

        MissionDataScript.amountCollected = 0;
        MissionDataScript.timeLeft = MissionDataScript.timeLimit;
        SpearRaycastScript.ResetCounter();
        GameObject.Find("IGC_UI").SetActive(false);
        LoadingManager.Instance.Load(MissionDataScript.GetSceneIndex());
    }

    void Update()
    {
        if (hintUI == null) return;
        bool show = playerInside && MissionDataScript.hasAcceptedMission && MissionDataScript.requiredAmount != 0 ;
        if (hintUI.activeSelf != show) hintUI.SetActive(show);
    }
}