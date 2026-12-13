using UnityEngine;
using UnityEngine.InputSystem;

public class MissionHint : MonoBehaviour
{
    [SerializeField] ShowUIScript showUIScript;
    [SerializeField] GameObject interactionHint;
    public InputAction InteractAction;
    private bool isPlayerNearby = false;
    private bool isUIOpen = false;
    [SerializeField] GameObject openBookHint;
    void Start()
    {
        interactionHint.SetActive(false);
    }
    void OnEnable()
    {
        InteractAction = InputSystem.actions.FindAction("Interact");
        InteractAction.performed += OnInteract;
        InteractAction.Enable();
    }

    private void OnDisable()
    {
            InteractAction.performed -= OnInteract;
            InteractAction.Disable();
    }
    private void OnInteract(InputAction.CallbackContext context) 
    {
        
        if (isPlayerNearby)
        {
            if (!isUIOpen)
            {
                showUIScript.showUI();
                isUIOpen = true;
            }
            else 
            {
                showUIScript.hideUI();
                isUIOpen = false;
            }
            
        }
    }
    private void OnTriggerEnter(Collider other) 
    {
        if (other.CompareTag("Player")) {
            //show e to open mission
            interactionHint.SetActive(true);
            isPlayerNearby = true;
            openBookHint.SetActive(false);
        }
       
    }
    private void OnTriggerExit(Collider other) 
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = false;
            interactionHint.SetActive(false);
            openBookHint.SetActive(true);
        }
    }
}
