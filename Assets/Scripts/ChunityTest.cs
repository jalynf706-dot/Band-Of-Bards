using UnityEngine;

public class ChunityTest : MonoBehaviour
{
    ChuckSubInstance chuck;

    void Start()
    {
        chuck = GetComponent<ChuckSubInstance>();

        chuck.RunCode(@"
            SinOsc s => dac;

            440 => s.freq;

            2::second => now;
        ");
    }
}