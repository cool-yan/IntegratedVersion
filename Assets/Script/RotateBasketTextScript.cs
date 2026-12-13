using UnityEngine;

public class RotateBasketTextScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Camera cam;

    void LateUpdate()
    {
        if (cam == null) return;

        Vector3 e = transform.eulerAngles;
        e.y = cam.transform.eulerAngles.y;
        transform.eulerAngles = e;
    }
}
