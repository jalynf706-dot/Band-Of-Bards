using System.Collections;
using System.Collections.Generic;
using System.Threading;                      // MIDI
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using Melanchall.DryWetMidi.Core;            // MIDI
using Melanchall.DryWetMidi.Multimedia;

public class RhythmGame : MonoBehaviour
{
    public RhythmAudio rhythmAudio;
    public TMP_Text instructionText;

    public Image[] beatLights;

    const int BEATS_PER_MEASURE = 4;
    float BEAT_LENGTH = 60f / RhythmSaveData.BPM;
    float passPercent = 70f;
    const int TARGET_MIDI_NOTE = 41;

    private int d20Roll;
    private bool d20Success;

    public GameObject dicePanel;
    public TMP_Text diceNumberText;
    public RectTransform diceImage;
    List<int> fullRhythm = new();

    //--------------------------------------------------
    // MIDI
    //--------------------------------------------------

    InputDevice midiDevice;                  // MIDI
    int pendingMidiHits = 0;                 // MIDI: written by MIDI thread
    bool midiHitThisFrame = false;           // MIDI: read by game code

    // Leave true to keep SPACE working for testing without the pad
    public bool allowSpaceFallback = true;   // MIDI

    // MIDI: the first device whose name contains this text is used (case-insensitive)
    public string midiDeviceNameContains = "Simmons";

    // Replaces Input.GetKeyDown(KeyCode.Space) everywhere
    bool HitPressed =>
        midiHitThisFrame ||

        (allowSpaceFallback &&
            (
                Input.GetKeyDown(KeyCode.Space)

                ||

                (UnityEngine.InputSystem.Gamepad.current != null &&
                 UnityEngine.InputSystem.Gamepad.current.buttonSouth.wasPressedThisFrame)
            )
        );

    void InitMidi()                          // MIDI
    {
        try
        {
            if (InputDevice.GetDevicesCount() == 0)
            {
                Debug.LogWarning("No MIDI input devices found.");
                return;
            }

            // Pick the device whose name contains midiDeviceNameContains
            foreach (var d in InputDevice.GetAll())
            {
                if (d.Name.IndexOf(midiDeviceNameContains,
                        System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    midiDevice = d;
                    break;
                }
                d.Dispose();
            }

            if (midiDevice == null)
            {
                Debug.LogWarning("No MIDI device matching '" + midiDeviceNameContains + "' found.");
                return;
            }

            midiDevice.EventReceived += OnMidiEvent;
            midiDevice.StartEventsListening();
        }
        catch (System.Exception ex)
        {
            // e.g. device is already open in another program
            Debug.LogWarning("Could not open MIDI device: " + ex.Message);
            midiDevice = null;
        }
    }

    void OnMidiEvent(object sender, MidiEventReceivedEventArgs e)   // MIDI
    {
        // Runs on a background thread: NO Unity API calls here
        if (e.Event is NoteOnEvent noteOn &&
            noteOn.NoteNumber == TARGET_MIDI_NOTE &&
            noteOn.Velocity > 0)
        {
            Interlocked.Increment(ref pendingMidiHits);
        }
    }

    void OnDestroy()                         // MIDI
    {
        if (midiDevice != null)
        {
            midiDevice.EventReceived -= OnMidiEvent;
            midiDevice.Dispose();            // keeps the device from staying locked after scene reload
            midiDevice = null;
        }
    }
    IEnumerator RollD20()
    {
        float delay = 0.015f;

        Vector3 startPos = diceImage.localPosition;

        float rollAngle = 0f;

        dicePanel.SetActive(true);

        instructionText.text = "Rolling D20...";

        for (int i = 0; i < 50; i++)
        {
            int tempRoll = Random.Range(1, 21);

            diceNumberText.text = tempRoll.ToString();

            // Spin fast at first, slower near the end
            rollAngle += Random.Range(35f, 70f);

            // Match position to rotation
            diceImage.localPosition =
                startPos +
                new Vector3(
                    Mathf.Sin(rollAngle * Mathf.Deg2Rad) * 150f,
                    Mathf.Sin(rollAngle * Mathf.Deg2Rad * 2f) * 75f,
                    0f
                );

            // Rotate the die
            diceImage.localEulerAngles =
                new Vector3(
                    0f,
                    0f,
                    rollAngle
                );

            yield return new WaitForSeconds(delay);

            // Gradually slow down
            delay += 0.003f;
        }

        d20Roll = Random.Range(1, 21);

        diceNumberText.text = d20Roll.ToString();

        d20Success = d20Roll >= 12;

        passPercent = d20Success ? 55f : 70f;

        // Smooth settle
        float settleTime = 0.5f;

        Vector3 currentPos = diceImage.localPosition;
        Quaternion currentRot = diceImage.localRotation;

        float timer = 0f;

        while (timer < settleTime)
        {
            timer += Time.deltaTime;

            float t = timer / settleTime;

            diceImage.localPosition =
                Vector3.Lerp(
                    currentPos,
                    startPos,
                    t
                );

            diceImage.localRotation =
                Quaternion.Lerp(
                    currentRot,
                    Quaternion.identity,
                    t
                );

            yield return null;
        }

        diceImage.localPosition = startPos;
        diceImage.localRotation = Quaternion.identity;

        instructionText.text =
            d20Success
            ? "Lucky Roll!\nD20 = " + d20Roll + "\nRequired Score Reduced to 55%"
            : "D20 = " + d20Roll + "\nRequired Score Remains 70%";

        yield return new WaitForSeconds(1.5f);

        dicePanel.SetActive(false);
    }

    //--------------------------------------------------
    // START
    //--------------------------------------------------

    IEnumerator Start()
    {
        InitMidi();                          // MIDI

        while (!rhythmAudio.IsReady)
        {
            yield return null;
        }

        yield return new WaitUntil(
            () => HitPressed
        );

        yield return null;

        StartCoroutine(
            GameFlow()
        );

    }

    IEnumerator GameFlow()
    {

        fullRhythm.Clear();
        yield return StartCoroutine(RollD20());
        if (d20Success)
        {
            yield return StartCoroutine(
                WaitForEnter(
                    "Lucky Roll! D20 = "
                    + d20Roll
                    + "\nRequired Score Reduced to 55%\nPress ENTER or X"
                )
            );
        }
        else
        {
            yield return StartCoroutine(
                WaitForEnter(
                    "D20 = "
                    + d20Roll
                    + "\nRequired Score Remains 70%\nPress ENTER or X"
                )
            );
        }

        //--------------------------------
        // ROUND 1
        //--------------------------------

        Debug.Log("ROUND 1");

        List<int> measure1 =
            GenerateMeasure();

        fullRhythm.AddRange(
            measure1
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Hear The Rhythm"
            )
        );

        yield return StartCoroutine(
            PlaybackPhase(
                fullRhythm
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Start Rhythm Check\nHit the pad to enter rhythm in time"   // MIDI text
            )
        );

        yield return StartCoroutine(
            CheckPhase(
                fullRhythm,
                false
            )
        );

        //--------------------------------
        // ROUND 2
        //--------------------------------

        Debug.Log("ROUND 2");

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Create Measure 2"
            )
        );

        yield return StartCoroutine(
            PlayerCreateMeasure(
                2
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Hear The Rhythm"
            )
        );

        yield return StartCoroutine(
            PlaybackPhase(
                fullRhythm
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Start Rhythm Check\nHit the pad to enter rhythm in time"   // MIDI text
            )
        );

        yield return StartCoroutine(
            CheckPhase(
                fullRhythm,
                false
            )
        );

        //--------------------------------
        // ROUND 3
        //--------------------------------

        Debug.Log("ROUND 3");

        List<int> measure3 =
            GenerateMeasure();

        fullRhythm.AddRange(
            measure3
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Hear The Rhythm"
            )
        );

        yield return StartCoroutine(
            PlaybackPhase(
                fullRhythm
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Start Rhythm Check\nHit the pad to enter rhythm in time"   // MIDI text
            )
        );

        yield return StartCoroutine(
            CheckPhase(
                fullRhythm,
                false
            )
        );

        //--------------------------------
        // ROUND 4
        //--------------------------------

        Debug.Log("ROUND 4");

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Create Measure 4"
            )
        );

        yield return StartCoroutine(
            PlayerCreateMeasure(
                4
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Hear The Rhythm"
            )
        );

        yield return StartCoroutine(
            PlaybackPhase(
                fullRhythm
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press A/Drum Hit To Start Rhythm Check\nHit the pad to enter rhythm in time"   // MIDI text
            )
        );

        yield return StartCoroutine(
            CheckPhase(
                fullRhythm,
                true
            )
        );
    }

    //--------------------------------------------------
    // PLAYER CREATE
    //--------------------------------------------------

    IEnumerator PlayerCreateMeasure(
        int measureNumber
    )
    {
        SetInstruction(
            "Create Measure "
            + measureNumber
            + " by hitting the pad in time with the beat"      // MIDI text
        );

        ClearBoard();

        List<int> measure =
            new List<int>();

        yield return StartCoroutine(
            CountIn()
        );

        for (
            int beat = 0;
            beat < 4;
            beat++
        )
        {
            bool hit = false;

            ShowCursor(
                measure.Count +
                fullRhythm.Count
            );

            float timer = 0f;

            while (
                timer < BEAT_LENGTH
            )
            {
                if (HitPressed)              // MIDI (was Input.GetKeyDown(KeyCode.Space))
                {
                    hit = true;

                    rhythmAudio
                        .PlayFlute();
                }

                timer +=
                    Time.deltaTime;

                yield return null;
            }

            measure.Add(
                hit ? 1 : 0
            );

            DrawPartialRhythm(
                measure,
                fullRhythm.Count
            );
        }

        fullRhythm.AddRange(
            measure
        );

        yield return new WaitForSeconds(
            1f
        );

        ClearBoard();
    }

    //--------------------------------------------------
    // PLAYBACK
    //--------------------------------------------------

    IEnumerator PlaybackPhase(
        List<int> rhythm
    )
    {
        DrawRhythm(
            rhythm
        );

        yield return StartCoroutine(
            CountIn()
        );

        SetInstruction(
            "Listen"
        );

        for (
            int beat = 0;
            beat < rhythm.Count;
            beat++
        )
        {
            DrawRhythm(
                rhythm
            );

            ShowCursor(
                beat
            );

            if (
                rhythm[beat]
                == 1
            )
            {
                rhythmAudio
                    .PlayFlute();
            }

            yield return new WaitForSeconds(
                BEAT_LENGTH
            );
        }

        ClearBoard();
    }

    //--------------------------------------------------
    // CHECK
    //--------------------------------------------------
    IEnumerator CheckPhase(
        List<int> expected,
        bool finalRound
    )
    {
        SetInstruction(
            "Repeat Rhythm"
        );

        List<int> player =
            new List<int>();

        ClearBoard();

        yield return StartCoroutine(
            CountIn()
        );

        SetInstruction(
            "Your Turn, Hit The Pad To Add Beats"     // MIDI text
        );

        for (
            int beat = 0;
            beat < expected.Count;
            beat++
        )
        {
            ShowCursor(
                beat
            );

            bool hit = false;

            float timer = 0f;

            while (
                timer < BEAT_LENGTH
            )
            {
                if (HitPressed)              // MIDI (was Input.GetKeyDown(KeyCode.Space))
                {
                    hit = true;

                    rhythmAudio
                        .PlayFlute();
                }

                timer +=
                    Time.deltaTime;

                yield return null;
            }

            player.Add(
                hit ? 1 : 0
            );

            DrawPlayerInput(
                player
            );
        }

        DrawPlayerInput(
            player
        );

        yield return new WaitForSeconds(
            0.5f
        );

        int correct = 0;

        for (
            int i = 0;
            i < expected.Count;
            i++
        )
        {
            if (
                expected[i] == 1 &&
                player[i] == 1
            )
            {
                beatLights[i].color =
                    Color.green;

                correct++;
            }
            else if (
                expected[i] == 0 &&
                player[i] == 0
            )
            {
                beatLights[i].color =
                    Color.gray;

                correct++;
            }
            else
            {
                beatLights[i].color =
                    Color.red;
            }
        }

        yield return new WaitForSeconds(
            2f
        );

        if (
            finalRound
        )
        {

            float percent =
                (
                    (float)correct
                    / expected.Count
                ) * 100f;

            yield return StartCoroutine(
                FinalResult(
                    percent
                )
            );
        }

        ClearBoard();
    }

    //--------------------------------------------------
    // FINAL RESULT
    //--------------------------------------------------

    IEnumerator FinalResult(
        float percent
    )
    {
        SetInstruction(
            "Score: "
            + percent.ToString("F1")
            + "%"
        );

        yield return new WaitForSeconds(
            3f
        );

        if (
            percent >= passPercent
        )
        {
            RhythmSaveData.SimonRhythm = new List<int>(fullRhythm);

            RhythmSaveData.SimonCompleted =
                true;

            SetInstruction(
                "Score: "
                + percent.ToString("F1")
                + "%\nSUCCESS! The Flute has joined your band!\nReturning to Overworld..."
            );

            yield return new WaitForSeconds(
                2f
            );

            SceneManager.LoadScene(
                "OverWorld"
            );
        }
        else
        {
            RhythmSaveData.SimonRhythm.Clear();
            RhythmSaveData.SimonCompleted =
                false;
            SetInstruction(
                "Score: "
                + percent.ToString("F1")
                + "%\nTRY AGAIN to get the Flute"
            );

            yield return new WaitForSeconds(
                2f
            );

            SceneManager.LoadScene(
                SceneManager
                    .GetActiveScene()
                    .name
            );
        }
    }

    //--------------------------------------------------
    // VISUALS
    //--------------------------------------------------
    IEnumerator WaitForEnter(
    string message
)
    {
        SetInstruction(message);

        // MIDI: the pad can also advance the menus
        yield return new WaitUntil(
            () => HitPressed
            ||
            Input.GetKeyDown(
                KeyCode.Return
            )
            ||
            Input.GetKeyDown(
                KeyCode.KeypadEnter
            )
            ||
            (UnityEngine.InputSystem.Gamepad.current != null &&
            UnityEngine.InputSystem.Gamepad.current.buttonWest.wasPressedThisFrame)
        );

        // MIDI: skip a frame so the same hit isn't seen by the next step
        yield return null;
    }
    void DrawRhythm(
        List<int> rhythm
    )
    {
        ClearBoard();

        for (
            int i = 0;
            i < rhythm.Count;
            i++
        )
        {
            if (
                rhythm[i] == 1
            )
            {
                beatLights[i]
                    .color =
                    Color.yellow;
            }
        }
    }

    void DrawPlayerInput(
        List<int> rhythm
    )
    {
        ClearBoard();

        for (
            int i = 0;
            i < rhythm.Count;
            i++
        )
        {
            if (
                rhythm[i] == 1
            )
            {
                beatLights[i]
                    .color =
                    Color.yellow;
            }
        }
    }

    void DrawPartialRhythm(
        List<int> rhythm,
        int offset
    )
    {
        ClearBoard();

        for (
            int i = 0;
            i < rhythm.Count;
            i++
        )
        {
            if (
                rhythm[i] == 1
            )
            {
                beatLights[
                    i + offset
                ].color =
                    Color.yellow;
            }
        }
    }

    void ShowCursor(
        int index
    )
    {
        if (
            index < 0 ||
            index >= beatLights.Length
        )
        {
            return;
        }

        beatLights[index].color =
            Color.white;
    }



    void ClearBoard()
    {
        foreach (
            Image light
            in beatLights
        )
        {
            light.color =
                Color.gray;
        }
    }

    //--------------------------------------------------
    // HELPERS
    //--------------------------------------------------

    List<int> GenerateMeasure()
    {
        List<int> measure =
            new();

        do
        {
            measure.Clear();

            for (
                int i = 0;
                i < 4;
                i++
            )
            {
                measure.Add(
                    Random.Range(
                        0,
                        2
                    )
                );
            }
        }
        while (
            !measure.Contains(
                1
            )
        );

        return measure;
    }

    IEnumerator CountIn()
    {
        SetInstruction(
            "Count In"
        );

        for (
            int i = 0;
            i < 4;
            i++
        )
        {
            rhythmAudio
                .PlayClick();

            yield return new WaitForSeconds(
                BEAT_LENGTH
            );
        }
    }

    void SetInstruction(
        string text
    )
    {

        if (
            instructionText
            != null
        )
        {
            instructionText.text =
                text;
        }
    }

    string RhythmToString(
        List<int> rhythm
    )
    {
        return "[" +
            string.Join(
                " ",
                rhythm
            ) +
            "]";
    }
    void Update()
    {
        // MIDI: latch pad hits into a one-frame flag (acts like GetKeyDown)
        midiHitThisFrame = Interlocked.Exchange(ref pendingMidiHits, 0) > 0;

        if (Input.GetKeyDown(KeyCode.F))
        {
            rhythmAudio.PlayFlute();
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            rhythmAudio.PlayClick();
        }
    }

}