using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class MissionTabUIScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Animator panelAnimator;
    public TextMeshProUGUI missionTitleText;
    public TextMeshProUGUI missionBodyText;
    private InputAction openTabAction;
    private bool isExpanded = false;
    void Start()
    {
        
    }

    void OnEnable()
    {
        openTabAction = InputSystem.actions.FindAction("OpenTab");
        openTabAction.performed += openTab;
        openTabAction.Enable();
        //Debug.log("OnEnable");
    }
    private void OnDisable()
    {
        openTabAction.performed -= openTab;
        openTabAction.Disable();
    }

    void openTab(InputAction.CallbackContext context)
    {
        isExpanded = !isExpanded;
        panelAnimator.SetBool("isExpanded", isExpanded);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void setMission(string title, string text)
    {
        if(missionTitleText != null && missionBodyText != null)
        {
            missionTitleText.text = title;
            missionBodyText.text = text;
        }
        isExpanded = true;
        panelAnimator.SetBool("isExpanded", isExpanded);
    }
}
