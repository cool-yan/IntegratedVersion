using UnityEngine;

public class HearingScript : MonoBehaviour
{
    [SerializeField] SnakeScript snakeScript;
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            snakeScript.HearPlayer(true);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            snakeScript.HearPlayer(false);
        }
    }

}
