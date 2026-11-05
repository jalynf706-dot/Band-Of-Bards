using UnityEngine;
using UnityEngine.InputSystem;

public class OverworldIntro : MonoBehaviour
{
    [SerializeField]
    private GameObject introPanel;

    private bool waitingForInput;

    private void Start()
    {
        Debug.Log("Intro Start");

        if (!RhythmSaveData.IntroMessageShown)
        {
            Debug.Log("Showing Intro");

            introPanel.SetActive(true);

            RhythmSaveData.IntroMessageShown = true;

            waitingForInput = true;

            Time.timeScale = 0f;
        }
    }

    private void Update()
    {
        if (!waitingForInput)
            return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log("Space Pressed");

            introPanel.SetActive(false);

            Time.timeScale = 1f;

            waitingForInput = false;
        }
    }
}