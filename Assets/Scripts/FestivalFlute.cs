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
        SinOsc fundamental => ADSR env => LPF filter => dac;
        SinOsc overtone => env;

        1046 => fundamental.freq;    // C6
        2092 => overtone.freq;       // 2nd harmonic

        0.12 => fundamental.gain;
        0.03 => overtone.gain;

        2200 => filter.freq;
        2 => filter.Q;

        env.set(10::ms, 40::ms, 0.7, 100::ms);
        
        env.keyOn();
        180::ms => now;
        
        env.keyOff();
        120::ms => now;
    ");
    }
}