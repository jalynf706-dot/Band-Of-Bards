using System.Collections;
using TMPro;
using UnityEngine;

public class FestivalConductor : MonoBehaviour
{
    public FestivalFlute flute;
    public FestivalDrum drum;

    public TMP_Text instructionText;

    IEnumerator Start()
    {
        instructionText.text =
            "Press ENTER To Start Performance";

        yield return new WaitUntil(
            () =>
            Input.GetKeyDown(
                KeyCode.Return
            )
            ||
            Input.GetKeyDown(
                KeyCode.KeypadEnter
            )
        );

        float secondsPerBeat =
            60f /
            RhythmSaveData.FestivalBPM;

        instructionText.text =
            "Performance";

        StartCoroutine(
            flute.PlayRhythm(
                secondsPerBeat
            )
        );

        StartCoroutine(
            drum.PlayRhythm(
                secondsPerBeat
            )
        );
    }

}
