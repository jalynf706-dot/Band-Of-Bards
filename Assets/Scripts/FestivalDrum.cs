using System.Collections;
using UnityEngine;

[RequireComponent(typeof(ChuckSubInstance))]
public class FestivalDrum : MonoBehaviour
{
    ChuckSubInstance chuck;

    public float beatLength = 1f;

    void Awake()
    {
        chuck =
            GetComponent<ChuckSubInstance>();
    }

    public IEnumerator PlayRhythm()
    {
        float startTime =
            Time.time;

        foreach (
            float beat
            in RhythmSaveData.DrumRhythm
        )
        {
            float targetTime =
                startTime +
                beat * beatLength;

            while (
                Time.time <
                targetTime
            )
            {
                yield return null;
            }

            PlayDrum();
        }
    }

    void PlayDrum()
    {
        chuck.RunCode(@"
            SinOsc low => dac;

            120 => low.freq;
            0.25 => low.gain;

            120::ms => now;

            low =< dac;
        ");
    }
}