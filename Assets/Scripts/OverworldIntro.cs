using UnityEngine;
using UnityEngine.InputSystem;

public class OverworldIntro : MonoBehaviour
{
    [SerializeField]
    private GameObject introPanel;

    private bool waitingForInput;
    private void Start()
    {
        RhythmSaveData.IntroMessageShown = false;

        if (!RhythmSaveData.IntroMessageShown)
        {
            introPanel.SetActive(true);

            RhythmSaveData.IntroMessageShown = true;

            waitingForInput = true;

            Time.timeScale = 0f;
        }
    }

    private void Update()
    {
        Debug.Log("waitingForInput = " + waitingForInput);
        if (!waitingForInput)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {

            introPanel.SetActive(false);
            Time.timeScale = 1f;
            waitingForInput = false;
        }

        if (Gamepad.current != null &&
            Gamepad.current.buttonSouth.wasPressedThisFrame)
        {
            Debug.Log("INTRO A DETECTED");
            introPanel.SetActive(false);
            Time.timeScale = 1f;
            waitingForInput = false;
        }
    }
}