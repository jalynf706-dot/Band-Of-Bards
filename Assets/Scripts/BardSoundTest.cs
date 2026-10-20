using UnityEngine;

[RequireComponent(typeof(ChuckSubInstance))]
public class BardSoundTest : MonoBehaviour
{
    void Start()
    {
        ChuckSubInstance chuck = GetComponent<ChuckSubInstance>();

        bool started = chuck.RunCode(@"
            SinOsc tone => ADSR envelope => dac;

            0.12 => tone.gain;
            envelope.set(
                10::ms,
                40::ms,
                0.6,
                120::ms
            );

            [60, 64, 67] @=> int notes[];

            for (0 => int i; i < notes.size(); i++)
            {
                Std.mtof(notes[i]) => tone.freq;

                envelope.keyOn();
                250::ms => now;

                envelope.keyOff();
                150::ms => now;
            }
        ");

        if (started)
            Debug.Log("Bard sound test started.");
        else
            Debug.LogError("ChucK could not start the sound test.");
    }
}
