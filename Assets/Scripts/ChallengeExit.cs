using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class ChallengeExit : MonoBehaviour
{
    void Update()
    {
        bool exitPressed = false;

        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            exitPressed = true;
        }

        if (Gamepad.current != null &&
            Gamepad.current.startButton.wasPressedThisFrame)
        {
            exitPressed = true;
        }

        if (exitPressed)
        {
            SceneManager.LoadScene("OverWorld");
        }
    }
}