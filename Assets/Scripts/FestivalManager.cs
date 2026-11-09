using UnityEngine;
using UnityEngine.InputSystem;

public class FestivalManager : MonoBehaviour
{
    [Header("Playback Instruments")]
    public FestivalFlute fluteScript;
    public FestivalDrum drumScript;

    [Header("Live Jam Instrument")]
    public AudioSource luteSource;

    void Start()
    {
        // 1. Calculate the speed based on the saved BPM from the Simon Says level
        float secondsPerBeat = 60f / RhythmSaveData.FestivalBPM;

        // 2. Trigger both background sequences to play simultaneously
        if (fluteScript != null && RhythmSaveData.SimonCompleted)
        {
            StartCoroutine(fluteScript.PlayRhythm(secondsPerBeat));
        }

        if (drumScript != null && RhythmSaveData.DrumCompleted)
        {
            StartCoroutine(drumScript.PlayRhythm(secondsPerBeat));
        }
    }

    void Update()
    {
        // 3. LIVE LUTE JAM (Keyboard placeholder for the Xbox controller/MIDI kit)
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            PlayLiveLute();
        }
    }

    void PlayLiveLute()
    {
        if (luteSource != null)
        {
            // Randomize pitch slightly for a more organic strumming feel
            luteSource.pitch = Random.Range(0.95f, 1.05f);
            luteSource.Play();
        }
    }
}