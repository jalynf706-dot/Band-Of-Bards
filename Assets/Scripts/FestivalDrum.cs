using System.Collections;
using UnityEngine;

public class FestivalDrum : MonoBehaviour
{
    public ChuckSubInstance chuck;

    public IEnumerator PlayRhythm(
        float secondsPerBeat
    )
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
                beat *
                secondsPerBeat;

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
            Noise n => LPF f => Gain g => dac;

            1200 => f.freq;
            0.25 => g.gain;

            120::ms => now;

            n =< f;
            g =< dac;
        ");
    }
}