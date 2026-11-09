using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class EndCreditsRestart : MonoBehaviour
{
    [SerializeField]
    private string overworldSceneName = "OverWorld";

    private void Update()
    {
        bool restartPressed = false;

        // Keyboard R
        if (Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            restartPressed = true;
        }

        // Xbox Start/Menu button
        if (Gamepad.current != null &&
            Gamepad.current.startButton.wasPressedThisFrame)
        {
            restartPressed = true;
        }

        if (restartPressed)
        {
            RhythmSaveData.ResetAll();

            Time.timeScale = 1f;

            SceneManager.LoadScene(overworldSceneName);
        }
    }
}
