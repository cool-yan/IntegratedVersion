using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class StoneGolemScript : MonoBehaviour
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
            Vector2 direction = InputSystem.actions.FindAction("Move").ReadValue<Vector2>();
            if (direction.magnitude > 0)
            {
                animator.SetBool("walk", true);
                animator.SetFloat("direction_x", direction.x);
                animator.SetFloat("direction_y", direction.y);
            }
            else
            {
                animator.SetBool("walk", false);
                animator.SetFloat("direction_x", 0);
                animator.SetFloat("direction_y", 0);

            }
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                animator.SetTrigger("attack");
            }
        }
    }
}
