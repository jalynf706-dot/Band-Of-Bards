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
        SinOsc low => Gain mix => dac;
        SinOsc middle => mix;
        SinOsc high => mix;
        Noise hand => LPF soften => mix;

        60 => low.freq; 
        95.4 => middle.freq; // 60 * 1.59
        128.4 => high.freq;  // 60 * 2.14

        1400 => soften.freq;
        0.65 => mix.gain;

        0 => low.gain;
        0 => middle.gain;
        0 => high.gain;
        0 => hand.gain;

        for (0 => int i; i < 280; i++)
        {
            i / 1000.0 => float t;
            1.0 => float attack;

            if (i < 3)
                i / 3.0 => attack;

            // Strength set to 1.0
            1.0 * attack => float level;

            0.32 * level * Math.exp(-t / 0.065) => low.gain;
            0.17 * level * Math.exp(-t / 0.035) => middle.gain;
            0.09 * level * Math.exp(-t / 0.022) => high.gain;
            0.18 * level * Math.exp(-t / 0.008) => hand.gain;

            1::ms => now;
        }

        for (0 => int i; i < 20; i++)
        {
            0.65 * (1.0 - i / 20.0) => mix.gain;
            1::ms => now;
        }

        0 => mix.gain;
    ");
    }
}