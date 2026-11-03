using UnityEngine;
using UnityEngine.InputSystem;

public class FestivalManager : MonoBehaviour
{
    [Header("Audio Players")]
    public AudioSource fluteSource;
    public AudioSource drumSource;
    public AudioSource luteSource; // The player's live instrument

    [Header("Flute Playback Settings")]
    public float fluteBeatsPerMinute = 120f;
    public float[] flutePitches = { 1f, 1.2f, 1.5f, 2f }; // Adjust pitch based on Simon Says integers

    private float festivalTimer = 0f;
    private bool concertStarted = false;

    private int drumIndex = 0;
    private int fluteIndex = 0;
    private float nextFluteTime = 0f;
    private float secondsPerBeat;

    void Start()
    {
        secondsPerBeat = 60f / fluteBeatsPerMinute;

        // Start the concert immediately for beta testing purposes
        StartConcert();
    }

    public void StartConcert()
    {
        concertStarted = true;
        festivalTimer = 0f;
        nextFluteTime = secondsPerBeat; // Flute plays on the beat
    }

    void Update()
    {
        // 1. LIVE JAM (Lute Player Input)
        // Uses the new Input System you already have in the project. 
        // Later, Vaughn will map this to the MIDI drum kit.
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            PlayLiveLute();
        }

        // 2. LAYERED PLAYBACK (The Master Sequencer)
        if (concertStarted)
        {
            festivalTimer += Time.unscaledDeltaTime;

            // Playback Adam's Drum Timestamps exactly as the player performed them
            if (drumIndex < RhythmData.drumTimestamps.Count)
            {
                if (festivalTimer >= RhythmData.drumTimestamps[drumIndex])
                {
                    drumSource.Play();
                    drumIndex++;
                }
            }

            // Playback Jalyn's Flute Sequence on a rigid beat grid
            if (fluteIndex < RhythmData.fluteSequence.Count)
            {
                if (festivalTimer >= nextFluteTime)
                {
                    // Map the saved Simon Says integer (0-3) to a pitch, then play
                    int noteData = RhythmData.fluteSequence[fluteIndex];
                    fluteSource.pitch = flutePitches[Mathf.Clamp(noteData, 0, 3)];
                    fluteSource.Play();

                    nextFluteTime += secondsPerBeat;
                    fluteIndex++;
                }
            }
        }
    }

    void PlayLiveLute()
    {
        // Randomize pitch slightly for a more "live" strumming feel
        luteSource.pitch = Random.Range(0.95f, 1.05f);
        luteSource.Play();
    }
}