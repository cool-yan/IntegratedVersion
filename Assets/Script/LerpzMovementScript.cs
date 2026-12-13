using UnityEngine;
using UnityEngine.InputSystem;

public class LerpzMovementScript : MonoBehaviour
{

    Animator animator;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        animator = GetComponent<Animator>();
    }

    // Update is called once per frame
    void Update()
    {
        if (Mouse.current != null)
        {
            if(Mouse.current.leftButton.wasPressedThisFrame)
            {
                animator.SetTrigger("kick");
            }
            if (InputSystem.actions.FindAction("Move").ReadValue<Vector2>().magnitude > 0) {
                animator.SetBool("walk", true);
            }
            else
            {
                animator.SetBool("walk", false);
            }


        }
    }
}
