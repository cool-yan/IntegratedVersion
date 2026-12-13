using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class OpenBiobook : MonoBehaviour
{
    [SerializeField] GameObject ingameControlUI;
    [SerializeField] MonoBehaviour playerMovement;
    public InputAction OpenBookAction;
    [SerializeField] GameObject Biobook;
    [SerializeField] TextMeshProUGUI  openBookHint;
    [SerializeField] GameObject openBookUI;
    private bool isBookOpen;
    void Start()
    {
        Biobook.SetActive(false);
        isBookOpen = false;
    }

    void OnEnable()
    {
        OpenBookAction = InputSystem.actions.FindAction("OpenBook");
        OpenBookAction.performed += OnOpenBook;
        OpenBookAction.Enable();
    }

    private void OnDisable()
    {
        OpenBookAction.performed -= OnOpenBook;
        OpenBookAction.Disable();
    }

    private void OnOpenBook(InputAction.CallbackContext context)
    {
        if (isBookOpen)
        {
            Biobook.SetActive(false);
            isBookOpen = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            ingameControlUI.SetActive(true);
            playerMovement.enabled = true;
            openBookHint.text = "Press B to open Biobook";
        }
        else if (!isBookOpen)
        {
            Biobook.SetActive(true);
            isBookOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            ingameControlUI.SetActive(false);
            playerMovement.enabled = false;

            openBookHint.text = "Press B to close Biobook";
        }
        else 
        {
            Debug.Log("Error");
        }
        
    }

}
