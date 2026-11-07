using UnityEngine;
using UnityEngine.InputSystem;

public class ControllerTest : MonoBehaviour
{
    void Update()
    {
        if (Gamepad.current.buttonWest.wasPressedThisFrame)
            Debug.Log("X Pressed");

        if (Gamepad.current.buttonSouth.wasPressedThisFrame)
            Debug.Log("A Pressed");
    }
}
