using System.Collections;
using UnityEngine;
using TMPro;

public class FestivalConductor : MonoBehaviour
{
    public FestivalFlute flute;
    public FestivalDrum drum;

    public TMP_Text instructionText;

    public RhythmAudio rhythmAudio;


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

        yield return StartCoroutine(
            CountIn()
        );

        instructionText.text =
            "Performance";

        StartCoroutine(
            flute.PlayRhythm()
        );

        StartCoroutine(
            drum.PlayRhythm()
        );
    }
    IEnumerator CountIn()
    {
        instructionText.text =
            "Count In";

        for (
            int i = 0;
            i < 4;
            i++
        )
        {
            rhythmAudio.PlayClick();

            yield return new WaitForSeconds(
                1f
            );
        }
    }
}
