using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FestivalDrum : MonoBehaviour
{
    public ChuckSubInstance chuck;

    public float beatLength = 1f;

    public IEnumerator PlayRhythm()
    {
        List<float> rhythm =
            RhythmSaveData.DrumRhythm;

        float startTime =
            Time.time;

        for (
            int i = 0;
            i < rhythm.Count;
            i++
        )
        {
            float targetTime =
                startTime +
                rhythm[i] *
                beatLength;

            while (
                Time.time
                < targetTime
            )
            {
                yield return null;
            }

            PlayDrumHit();
        }
    }

    void PlayDrumHit()
    {
        chuck.RunCode(@"
            SinOsc s => dac;

            120 => s.freq;
            0.3 => s.gain;

            120::ms => now;

            s =< dac;
        ");
    }
}
