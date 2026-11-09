using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement; // Required for loading the end screen

public class FestivalConductor : MonoBehaviour
{
    public FestivalFlute flute;
    public FestivalDrum drum;
    public TMP_Text instructionText;

    [Header("Optional UI Backdrop")]
    public GameObject backdropPanel;

    IEnumerator Start()
    {
        // 1. Initial Prompt
        instructionText.text = "We've made it to the festival! Good work with your musical talent! Now let's hear the results!\n\nPress ENTER or (X) To Start Performance";
        if (backdropPanel != null) backdropPanel.SetActive(true);

        // 2. Wait for Start Input
        yield return new WaitUntil(() =>
            (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame)
        );

        float secondsPerBeat = 60f / RhythmSaveData.FestivalBPM;

        // 3. Clear UI for the Performance
        instructionText.text = "";
        if (backdropPanel != null) backdropPanel.SetActive(false);

        // 4. Start backing tracks and track when they finish
        Coroutine fluteCoroutine = StartCoroutine(flute.PlayRhythm(secondsPerBeat));
        Coroutine drumCoroutine = StartCoroutine(drum.PlayRhythm(secondsPerBeat));

        // Wait for both the flute and drum to finish their sequences
        yield return fluteCoroutine;
        yield return drumCoroutine;

        // 5. The End Prompt (Allows the player to keep jamming until they decide to stop)
        if (backdropPanel != null) backdropPanel.SetActive(true);
        instructionText.text = "Encore! Great jamming!\n\nPress (B) or BACKSPACE to end the game.";

        // 6. Wait for End Input
        yield return new WaitUntil(() =>
            (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame) // buttonEast is 'B'
        );

        // 7. Load the End Screen (Replace "EndCredits" with your group's actual final scene name)
        SceneManager.LoadScene("EndCredits");
    }
}