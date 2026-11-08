using UnityEngine;

public class RhythmAudio : MonoBehaviour
{
    private ChuckSubInstance chuck;

    public bool IsReady
    {
        get { return chuck != null; }
    }

    void Start()
    {
        chuck = GetComponent<ChuckSubInstance>();

        Debug.Log("RhythmAudio Start");

        chuck.RunCode(@"
global Event clickTrack;
global Event fluteNote;

//----------------------------------
// CLICK TRACK
//----------------------------------

spork ~ ClickTrack();

fun void ClickTrack()
{
    while(true)
    {
        clickTrack => now;

        SinOsc s => dac;

        1200 => s.freq;
        0.20 => s.gain;

        100::ms => now;

        s =< dac;
    }
}

//----------------------------------
// FLUTE SOUND
//----------------------------------

while(true)
{
    fluteNote => now;

    SinOsc fundamental => ADSR env => LPF filter => dac;
    SinOsc overtone => env;

    1046 => fundamental.freq;    // C6
    2092 => overtone.freq;       // 2nd harmonic

    0.12 => fundamental.gain;
    0.03 => overtone.gain;

    2200 => filter.freq;
    2 => filter.Q;

    env.set(
        10::ms,
        40::ms,
        0.7,
        100::ms
    );

    env.keyOn();

    180::ms => now;

    env.keyOff();

    120::ms => now;

    overtone =< env;
    fundamental =< env;
    env =< filter;
    filter =< dac;
}
");

        Debug.Log("Chuck = " + chuck);
    }

    public void PlayClick()
    {
        if (chuck == null)
            return;

        chuck.BroadcastEvent("clickTrack");
    }

    public void PlayFlute()
    {
        if (chuck == null)
            return;

        chuck.BroadcastEvent("fluteNote");
    }
}