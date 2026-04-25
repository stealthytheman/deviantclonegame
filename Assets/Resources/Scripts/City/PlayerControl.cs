using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerControl : MonoBehaviour
{
    [Tooltip("Horizontal movement speed in units per second.")]
    public float moveSpeed = 5f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        float horizontalInput = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            {
                horizontalInput -= 1f;
            }
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            {
                horizontalInput += 1f;
            }
        }

        if (Gamepad.current != null)
        {
            horizontalInput += Gamepad.current.leftStick.x.ReadValue();
        }

        horizontalInput = Mathf.Clamp(horizontalInput, -1f, 1f);

        Vector3 displacement = new Vector3(horizontalInput, 0f, 0f) * moveSpeed * Time.deltaTime;

        if (rb != null)
        {
            rb.MovePosition(rb.position + displacement);
        }
        else
        {
            transform.position += displacement;
        }
    }
}
