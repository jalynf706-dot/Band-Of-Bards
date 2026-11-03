using System.Collections.Generic;

public static class RhythmData
{
    //Simon Says challenge will save its sequence of notes here
    public static List<int> fluteSequence = new List<int>();

    //Drum challenge will save the exact timings of the player's claps here
    public static List<float> drumTimestamps = new List<float>();
}