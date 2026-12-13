using UnityEngine;
using UnityEngine.InputSystem;

public class Move1 : MonoBehaviour
{
    InputAction moveAction;
    public float moveSpeed;
  
    void OnEnable()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        moveAction.Enable();
    }

    

    // Update is called once per frame
    void Update()
    {
        Vector2 movement = moveAction.ReadValue<Vector2>();

        //Debug.Log($"Horizontal {movement.x}, Vertical {movement.y}");
        //transform.Translate(Input.GetAxis("horizontal"), 0, Input.GetAxis("vetical"));
        transform.Translate(movement.x * moveSpeed * Time.deltaTime, 0, movement.y * moveSpeed * Time.deltaTime);
        
    }
}
