using System.Collections.Generic;

public static class RhythmSaveData
{
    public static List<int> SimonRhythm = new List<int>();
    public static List<float> DrumRhythm = new List<float>();

    public static float BPM = 70f;
    public static bool SimonCompleted = false;
    public static bool DrumCompleted = false;
    public static bool IntroMessageShown = false;

    public static void ResetAll()
    {
        SimonRhythm.Clear();
        DrumRhythm.Clear();

        SimonCompleted = false;
        DrumCompleted = false;

        IntroMessageShown = false;
    }
}