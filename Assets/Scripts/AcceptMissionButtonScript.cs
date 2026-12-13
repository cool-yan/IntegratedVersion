using TMPro;
using UnityEngine;

public class AcceptMissionButtonScript : MonoBehaviour
{
    [SerializeField] GameObject acceptButton;
    [SerializeField] TextMeshProUGUI buttonText;
    private bool isAccept;

     public void showUI() 
     {
        if (isAccept)
        {
            buttonText.text = "Cancel";
        }
        else
        {
            buttonText.text = "Accept";
        }
     }

    public void buttonClick()
    {
        isAccept = (isAccept) ? false : true;
    }
}
