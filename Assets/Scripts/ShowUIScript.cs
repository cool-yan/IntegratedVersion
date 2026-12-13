using UnityEngine;
using UnityEngine.UI;

public class ShowUIScript : MonoBehaviour
{ 
    Canvas renderSetting;
    public GameObject igcs;
    CanvasScaler resolutionSetting;
    Vector3 worldScale;
    RectTransform mission1;
    RectTransform mission2;
    RectTransform mission3;
    RectTransform mission4;
    RectTransform normalResolution;
    [SerializeField] MonoBehaviour playerMovement;
    [SerializeField] GameObject closeUIHint;
    [SerializeField] GameObject interactionHint;
    private Vector3 worldPosition;
    private Vector3 world;

    void Start()
    {
        renderSetting = GetComponent<Canvas>();
        resolutionSetting = GetComponent<CanvasScaler>();
        normalResolution = GetComponent<RectTransform>();

        worldPosition = transform.localPosition;
        worldScale = transform.localScale;

        mission1 = GameObject.Find("Mission1").GetComponent<RectTransform>();
        mission2 = GameObject.Find("Mission2").GetComponent<RectTransform>();
        mission3 = GameObject.Find("Mission3").GetComponent<RectTransform>();
        mission4 = GameObject.Find("Mission4").GetComponent<RectTransform>();

        closeUIHint.SetActive(false);
        

    }
    public void showUI() 
    {
        closeUIHint.SetActive(true);
        interactionHint.SetActive(false);
        igcs.SetActive(false);

        renderSetting.renderMode = RenderMode.ScreenSpaceOverlay;
        resolutionSetting.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        resolutionSetting.referenceResolution = new Vector2(1920, 1080);
        resolutionSetting.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        resolutionSetting.matchWidthOrHeight = 0.5f;

        mission1.sizeDelta = new Vector2(1800, 1000);
        mission2.sizeDelta = new Vector2(1800, 1000);
        mission3.sizeDelta = new Vector2(1800, 1000);
        mission4.sizeDelta = new Vector2(1800, 1000);
        transform.localScale = worldScale;


        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        playerMovement.enabled = false;
    }
    public void hideUI() 
    {
        renderSetting.renderMode = RenderMode.WorldSpace;
        normalResolution.sizeDelta = new Vector2(1600, 900);
        igcs.SetActive(true);

        mission1.sizeDelta = new Vector2(1600, 900);
        mission2.sizeDelta = new Vector2(1600, 900);
        mission3.sizeDelta = new Vector2(1600, 900);
        mission4.sizeDelta = new Vector2(1600, 900);
        transform.localScale = worldScale;
        transform.localPosition = worldPosition;
            

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        playerMovement.enabled = true;
        closeUIHint.SetActive(false);
        interactionHint.SetActive(true);
    }
}
