using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FestivalFlute : MonoBehaviour
{
    public RhythmAudio rhythmAudio;

    public float beatLength = 1f;

    public IEnumerator PlayRhythm()
    {
        List<int> rhythm =
            RhythmSaveData.SimonRhythm;

        for (
            int beat = 0;
            beat < rhythm.Count;
            beat++
        )
        {
            if (
                rhythm[beat] == 1
            )
            {
                rhythmAudio.PlayClick();
            }

            yield return new WaitForSeconds(
                beatLength
            );
        }
    }
}