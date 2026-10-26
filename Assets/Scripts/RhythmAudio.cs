using UnityEngine;

public class RhythmAudio : MonoBehaviour
{
    private ChuckSubInstance chuck;

    void Start()
    {
        chuck = GetComponent<ChuckSubInstance>();
        Debug.Log("Chuck = " + chuck);

        chuck.RunCode(@"
        global Event clickTrack;

        while(true)
        {
            clickTrack => now;

            SinOsc s => dac;

            1200 => s.freq;
            0.2 => s.gain;

            100::ms => now;

            s =< dac;
        }

");
    }
    public void PlayClick()
    {
        if (chuck == null)
        {
            Debug.LogError("Chuck is NULL");
            return;
        }

        chuck.BroadcastEvent("clickTrack");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            PlayClick();
        }
    }
}