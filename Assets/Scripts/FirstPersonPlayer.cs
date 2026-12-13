using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Simple first-person player: WASD to move, mouse to look, Shift to run.
[RequireComponent(typeof(CharacterController))]
public class FirstPersonPlayer : MonoBehaviour
{
    public float walkSpeed = 3f, runSpeed = 5.5f, lookSpeed = 0.12f, gravity = -20f;
    public Transform cam;
    public bool controlEnabled = true;
    // set by the rifle: scoping slows the look and adds a little breathing
    public float lookScale = 1f;
    public Vector2 swayDeg;
    public float rollDeg;
    CharacterController cc;
    float pitch, yVel;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        Lock(true);
    }

    public static void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void Update()
    {
        if (!controlEnabled) return;
        Vector2 move, look;
        bool run;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current; var m = Mouse.current;
        if (k == null || m == null) return;
        move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                           (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
        look = m.delta.ReadValue() * lookSpeed;
        run = k.leftShiftKey.isPressed;
#else
        move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2f;
        run = Input.GetKey(KeyCode.LeftShift);
#endif
        look *= lookScale;
        transform.Rotate(0, look.x, 0);
        pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
        if (cam != null) cam.localRotation = Quaternion.Euler(pitch + swayDeg.y, swayDeg.x, rollDeg);

        Vector3 dir = transform.right * move.x + transform.forward * move.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        if (cc.isGrounded && yVel < 0) yVel = -2f;
        yVel += gravity * Time.deltaTime;
        cc.Move((dir * (run ? runSpeed : walkSpeed) + Vector3.up * yVel) * Time.deltaTime);
    }
}
