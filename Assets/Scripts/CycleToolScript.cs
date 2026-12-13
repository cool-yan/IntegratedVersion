using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;


[System.Serializable]
public class ToolSlot
{
    public string toolName;
    public Sprite toolIcon;
    public GameObject toolObject;
    public bool IsEmpty => string.IsNullOrEmpty(toolName);
}

public class CycleToolScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public static CycleToolScript Instance;

    public SpearRaycastScript srs;
    public Transform panelParent;
    public Transform rightHandMount;


    public ToolSlot mainTool = new ToolSlot();

    public InputAction cycleToolAction;
    private Image slotHighlights;
    private Image slotIcons;
    private GameObject currentToolObject;

    private void Awake()
    {
        Instance = this;
        if (panelParent != null && panelParent.childCount > 0)
        {
            Transform slotTransform = panelParent.GetChild(0);

            Transform highlightObj = slotTransform.Find("Highlight");
            if (highlightObj != null)
                slotHighlights = highlightObj.GetComponent<Image>();

            Transform iconObj = slotTransform.Find("Icon");
            if (iconObj != null)
                slotIcons = iconObj.GetComponent<Image>();
        }
    }

    void Start()
    {
        RefreshUI();
        EquipSelectedTool(); 
    }

    private void EquipSelectedTool()
    {
        if (currentToolObject != null)
            Destroy(currentToolObject);

        if (!mainTool.IsEmpty && mainTool.toolObject != null && rightHandMount != null)
        {
            currentToolObject = Instantiate(mainTool.toolObject, rightHandMount);
            currentToolObject.transform.localPosition = Vector3.zero;
            currentToolObject.transform.localRotation = Quaternion.identity;
            srs.spearController = currentToolObject.GetComponent<SpearController>();
        }
    }


    public bool EquipNewTool(string toolName, Sprite icon, GameObject heldPrefab)
    {
        if (!mainTool.IsEmpty && mainTool.toolName == toolName)
            return false;

        mainTool.toolName = toolName;
        mainTool.toolIcon = icon;
        mainTool.toolObject = heldPrefab;

        RefreshUI();
        EquipSelectedTool();
        return true;
    }

    public ToolSlot GetActiveWeapon() => mainTool;

    public void RefreshUI()
    {
        bool hasTool = !mainTool.IsEmpty;

        if (slotHighlights != null)
            slotHighlights.enabled = hasTool;

        if (slotIcons != null)
        {
            slotIcons.enabled = hasTool;
            if (hasTool)
                slotIcons.sprite = mainTool.toolIcon;
        }

    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
