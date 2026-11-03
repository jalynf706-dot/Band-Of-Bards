using System.Collections;
using UnityEngine;

public class FestivalFlute : MonoBehaviour
{
    public ChuckSubInstance chuck;

    public IEnumerator PlayRhythm(
        float secondsPerBeat
    )
    {
        foreach (
            int beat
            in RhythmSaveData.SimonRhythm
        )
        {
            if (beat == 1)
            {
                PlayFlute();
            }

            yield return new WaitForSeconds(
                secondsPerBeat
            );
        }
    }

    void PlayFlute()
    {

        chuck.RunCode(@"
            Flute f => JCRev r => dac;

            0.2 => f.gain;
            0.15 => r.mix;

            Std.mtof(72) => f.freq;

            250::ms => now;

            f =< r;
            r =< dac;
        ");
    }
}