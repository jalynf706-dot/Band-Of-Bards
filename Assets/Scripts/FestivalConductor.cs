using System.Collections;
using UnityEngine;

public class FestivalConductor : MonoBehaviour
{
    public FestivalFlute flute;
    public FestivalDrum drums;

    IEnumerator Start()
    {
        if (
            !RhythmSaveData
            .SimonCompleted
        )
        {
            Debug.LogError(
                "Simon rhythm missing."
            );

            yield break;
        }

        if (
            !RhythmSaveData
            .DrumCompleted
        )
        {
            Debug.LogError(
                "Drum rhythm missing."
            );

            yield break;
        }

        Debug.Log(
            "Festival Starting"
        );

        StartCoroutine(
            flute.PlayRhythm()
        );

        StartCoroutine(
            drums.PlayRhythm()
        );
    }
}
