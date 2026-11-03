using System.Collections;
using UnityEngine;

[RequireComponent(typeof(ChuckSubInstance))]
public class FestivalFlute : MonoBehaviour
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
                beatLength
            );
        }
    }

    void PlayFlute()
    {
        chuck.RunCode(@"
            Flute f => JCRev r => dac;

            0.15 => f.gain;
            0.15 => r.mix;

            Std.mtof(72) => f.freq;

            250::ms => now;

            f =< r;
            r =< dac;
        ");
    }
}