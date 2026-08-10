using UnityEngine;
using UnityEngine.InputSystem;

public class AdvancedAiming : MonoBehaviour
{
    private Camera mainCam;
    private Vector3 mousePos;
    private bool isAiming = false;
    private SpriteRenderer crosshair;

    void Start()
    {
        mainCam = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<Camera>();
        crosshair = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame)
        {
            isAiming = !isAiming;
            crosshair.enabled = isAiming;
        }

        mousePos = mainCam.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        Vector3 rotation = mousePos - transform.position;

        float rotZ = Mathf.Atan2(rotation.y, rotation.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0, 0, rotZ);
    }
}
