using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Multimedia;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

using MidiInputDevice = Melanchall.DryWetMidi.Multimedia.InputDevice;

[RequireComponent(typeof(ChuckSubInstance))]
public class BardAudition : MonoBehaviour
{
    public enum TrialInputMode
    {
        KeyboardAndMicrophone,
        ControllerAndMidi
    }

    [Header("Input mode")]
    public TrialInputMode inputMode =
        TrialInputMode.KeyboardAndMicrophone;

    [Tooltip("Allow clapping in Keyboard + Mic mode. Turn off for keyboard-only testing.")]
    public bool enableMicrophoneClaps = true;

    [Header("Audition settings")]
    public float beatsPerMinute = RhythmSaveData.BPM;
    public float timingTolerance = 0.35f;

    [Tooltip("Input latency compensation. Start at 0 to 0.02 for MIDI.")]
    public float inputOffsetSeconds = 0.02f;

    [Range(0, 100)]
    public int passingScore = 60;

    [Header("MIDI input")]
    [Tooltip("Leave empty to prefer Simmons, otherwise use the first available device.")]
    public string midiDeviceName = "";

    public int target_midi_note = 41;

    [Header("MIDI hit filtering")]
    [Range(1, 127)]
    public int minimumMidiVelocity = 25;

    [Range(0f, 0.25f)]
    public float midiRetriggerSeconds = 0.10f;

    [Header("MIDI diagnostics")]
    public int lastMidiVelocity;
    public int acceptedMidiHits;
    public int ignoredSoftMidiHits;
    public int ignoredDuplicateMidiHits;

    [Header("NPC drums - in performance order")]
    public DrumHitVisual npc1Drum;
    public DrumHitVisual npc2Drum;
    public DrumHitVisual npc3Drum;

    [Header("NPC display names")]
    public string npc1Name = "NPC 1";
    public string npc2Name = "NPC 2";
    public string npc3Name = "NPC 3";

    [Header("Turn pacing")]
    [Min(0f)]
    public float pauseBetweenTurns = 1.5f;

    [Header("Help")]
    public bool showRhythmHints = false;

    [Header("Bardic Inspiration")]
    [Range(0f, 0.02f)]
    public float inspirationSecondsPerPoint = 0.01f;
    [Tooltip("Let the player enter a real d6 result instead of rolling randomly.")]
    public bool usePhysicalDice = false;
    [Range(1, 6)]
    public int physicalDiceResult = 1;

    [Header("Victory performance")]
    public Transform bardPerformer;

    [Header("Return scene")]
    public string returnSceneName = "OverWorld";

    public bool IsRecruited => recruited;
    public bool IsPlayerTurn => listening;

    public event System.Action GuideDrumHit;
    public event System.Action PlayerDrumHit;

    public static float[] FestivalDrumBeats { get; private set; }
        = new float[0];

    public static float[] FestivalDrumStrengths { get; private set; }
        = new float[0];

    public static float FestivalDrumBPM { get; private set; } = 70f;

    public static float FestivalDrumLengthBeats { get; private set; }
        = 16f;

    public static bool HasFestivalDrumPart =>
        FestivalDrumBeats.Length > 0;

    private readonly float[][] patterns =
    {
        new float[] { 0f, 1f, 2f, 3f },
        new float[] { 0f, 1f, 1.5f, 2f, 3f },
        new float[] { 0f, 0.5f, 1f, 2f, 3f, 3.5f }
    };

    private readonly string[] rhythmHints =
    {
        "Correct rhythm: 1, 2, 3, 4",
        "Correct rhythm: 1, 2, AND after 2, 3, 4",
        "Correct rhythm: 1, AND after 1, 2, 3, 4, AND after 4"
    };

    private ChuckSubInstance chuck;
    private BardClapDetector clapDetector;
    private MidiInputDevice midiInput;
    private Texture2D panelTexture;

    private struct MidiHit
    {
        public long ticks;
        public int note;
        public int velocity;
    }

    private readonly ConcurrentQueue<MidiHit> midiHits =
        new ConcurrentQueue<MidiHit>();

    private readonly System.Diagnostics.Stopwatch midiClock =
        System.Diagnostics.Stopwatch.StartNew();

    private double lastAcceptedMidiTime = double.NegativeInfinity;
    private float lastLocalHitTime = float.NegativeInfinity;

    private TrialInputMode connectedMode;

    private int round;
    private int correctHits;
    private int extraHits;

    private bool busy;
    private bool listening;
    private bool passed;
    private bool recruited;

    private float secondsPerBeat;
    private float tolerance;
    private float inputOffset;
    private float playerStart;

    private float[] currentPattern;
    private bool[] matched;

    private Vector3 bardStartingScale;
    private bool animatingBard;

    private bool inspirationUsed;
    private bool rollingInspiration;
    private int inspirationRoll;
    private float pendingInspirationBonus;
    private float activeInspirationBonus;

    private string instruction =
        "Listen to the guide, then watch the other drummers.";

    private string feedback =
        "Only one NPC copies the rhythm correctly. "
        + "On your turn, repeat the GUIDE'S original rhythm.";

    private string result = "";

    private string inspirationMessage =
        "One Inspiration d6 available. Roll before an attempt for easier timing.";

    private string midiStatus = "MIDI not selected.";

    void Start()
    {
        chuck = GetComponent<ChuckSubInstance>();
        clapDetector = GetComponent<BardClapDetector>();

        if (clapDetector != null)
            clapDetector.ClapDetected += HandleMicrophoneClap;

        ApplyInputMode();
    }

    // ---------------------------------------------------------------
    // INPUT MODES
    // ---------------------------------------------------------------

    void ApplyInputMode()
    {
        CloseMidiInput();
        ClearMidiQueue();

        connectedMode = inputMode;
        lastAcceptedMidiTime = double.NegativeInfinity;
        lastLocalHitTime = float.NegativeInfinity;

        if (inputMode == TrialInputMode.ControllerAndMidi)
            OpenMidiInput();
        else
            midiStatus = "MIDI not selected.";
    }

    void ToggleInputMode()
    {
        if (busy || rollingInspiration)
            return;

        inputMode =
            inputMode == TrialInputMode.KeyboardAndMicrophone
            ? TrialInputMode.ControllerAndMidi
            : TrialInputMode.KeyboardAndMicrophone;

        ApplyInputMode();
    }

    void HandleMicrophoneClap()
    {
        if (!isActiveAndEnabled
            || inputMode != TrialInputMode.KeyboardAndMicrophone
            || !enableMicrophoneClaps
            || !listening)
        {
            return;
        }

        HandleLocalHit();
    }

    void HandleLocalHit()
    {
        if (!listening)
            return;

        // Helps prevent a key tap and its microphone sound
        // from immediately counting as two separate hits.
        float now = Time.unscaledTime;

        if (now - lastLocalHitTime < 0.10f)
            return;

        lastLocalHitTime = now;
        HandleClap();
    }

    // ---------------------------------------------------------------
    // MIDI
    // ---------------------------------------------------------------

    void OpenMidiInput()
    {
        try
        {
            int count = MidiInputDevice.GetDevicesCount();

            if (count == 0)
            {
                midiStatus = "No MIDI device found. Gamepad still works.";
                Debug.LogWarning(midiStatus, this);
                return;
            }

            if (!string.IsNullOrWhiteSpace(midiDeviceName))
            {
                midiInput = MidiInputDevice.GetByName(midiDeviceName);
            }
            else
            {
                int selectedIndex = 0;
                bool foundSimmons = false;

                for (int i = 0; i < count; i++)
                {
                    using (MidiInputDevice device =
                        MidiInputDevice.GetByIndex(i))
                    {
                        Debug.Log(
                            "MIDI device " + i + ": " + device.Name,
                            this
                        );

                        if (!foundSimmons &&
                            device.Name.IndexOf(
                                "Simmons",
                                System.StringComparison.OrdinalIgnoreCase
                            ) >= 0)
                        {
                            selectedIndex = i;
                            foundSimmons = true;
                        }
                    }
                }

                midiInput = MidiInputDevice.GetByIndex(selectedIndex);
            }

            midiInput.EventReceived += OnMidiEventReceived;
            midiInput.StartEventsListening();

            midiStatus =
                "MIDI: " + midiInput.Name
                + " | Drum note: " + target_midi_note;

            Debug.Log(midiStatus, this);
        }
        catch (System.Exception ex)
        {
            CloseMidiInput();
            midiStatus = "MIDI connection failed. Gamepad still works.";
            Debug.LogError(
                "Could not open MIDI input: " + ex.Message,
                this
            );
        }
    }

    // Background thread: collect data only.
    void OnMidiEventReceived(object sender, MidiEventReceivedEventArgs e)
    {
        if (e.Event is NoteOnEvent noteOn
            && (byte)noteOn.Velocity > 0)
        {
            midiHits.Enqueue(new MidiHit
            {
                ticks = midiClock.ElapsedTicks,
                note = (byte)noteOn.NoteNumber,
                velocity = (byte)noteOn.Velocity
            });
        }
    }

    void CloseMidiInput()
    {
        if (midiInput == null)
            return;

        midiInput.EventReceived -= OnMidiEventReceived;
        midiInput.Dispose();
        midiInput = null;
    }

    void ClearMidiQueue()
    {
        while (midiHits.TryDequeue(out _)) { }
    }

    // ---------------------------------------------------------------
    // INPUT PROCESSING
    // ---------------------------------------------------------------

    void Update()
    {
        if (chuck == null)
            return;

        // Also support changing the mode in the Inspector while idle.
        if (inputMode != connectedMode)
        {
            if (busy || rollingInspiration)
                inputMode = connectedMode;
            else
                ApplyInputMode();
        }

        bool confirmPressed = false;
        bool inspirationPressed = false;
        bool drumPressed = false;

#if ENABLE_INPUT_SYSTEM
        if (inputMode == TrialInputMode.KeyboardAndMicrophone)
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null)
            {
                confirmPressed =
                    keyboard.enterKey.wasPressedThisFrame
                    || keyboard.numpadEnterKey.wasPressedThisFrame;

                inspirationPressed =
                    keyboard.iKey.wasPressedThisFrame;

                drumPressed =
                    keyboard.spaceKey.wasPressedThisFrame;
            }
        }
        else
        {
            Gamepad pad = Gamepad.current;

            if (pad != null)
            {
                confirmPressed = pad.buttonWest.wasPressedThisFrame;
                inspirationPressed = pad.buttonNorth.wasPressedThisFrame;
                drumPressed = pad.buttonSouth.wasPressedThisFrame;
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (inputMode == TrialInputMode.KeyboardAndMicrophone)
        {
            confirmPressed =
                Input.GetKeyDown(KeyCode.Return)
                || Input.GetKeyDown(KeyCode.KeypadEnter);

            inspirationPressed = Input.GetKeyDown(KeyCode.I);
            drumPressed = Input.GetKeyDown(KeyCode.Space);
        }
#endif

        if (inspirationPressed
            && !busy
            && !rollingInspiration
            && !inspirationUsed
            && !recruited)
        {
            ClearMidiQueue();
            StartCoroutine(RollBardicInspiration());
            return;
        }

        if (listening && drumPressed)
            HandleLocalHit();

        while (midiHits.TryDequeue(out MidiHit hit))
        {
            if (inputMode != TrialInputMode.ControllerAndMidi)
                continue;

            if (hit.note != target_midi_note)
                continue;

            lastMidiVelocity = hit.velocity;

            if (hit.velocity < Mathf.Clamp(minimumMidiVelocity, 1, 127))
            {
                ignoredSoftMidiHits++;
                continue;
            }

            double hitTime =
                hit.ticks
                / (double)System.Diagnostics.Stopwatch.Frequency;

            double minimumGap =
                Mathf.Clamp(midiRetriggerSeconds, 0f, 0.25f);

            if (hitTime - lastAcceptedMidiTime < minimumGap)
            {
                ignoredDuplicateMidiHits++;
                continue;
            }

            lastAcceptedMidiTime = hitTime;
            acceptedMidiHits++;

            if (listening)
            {
                float age = (float)(
                    (midiClock.ElapsedTicks - hit.ticks)
                    / (double)System.Diagnostics.Stopwatch.Frequency
                );

                HandleClap(age);
            }
            else if (!busy && !rollingInspiration)
            {
                confirmPressed = true;
            }
        }

        if (confirmPressed && !busy && !rollingInspiration)
            StartOrRetryRound();
    }

    // ---------------------------------------------------------------
    // INSPIRATION
    // ---------------------------------------------------------------

    IEnumerator RollBardicInspiration()
    {
        if (busy || recruited || inspirationUsed
            || rollingInspiration || chuck == null)
        {
            yield break;
        }

        inspirationUsed = true;
        rollingInspiration = true;

        // Capture the chosen mode and result when the roll is used.
        bool physicalRoll = usePhysicalDice;

        int finalRoll = physicalRoll
            ? Mathf.Clamp(physicalDiceResult, 1, 6)
            : Random.Range(1, 7);

        if (physicalRoll)
        {
            inspirationRoll = finalRoll;

            inspirationMessage =
                "Your physical d6 roll: [" + finalRoll + "]";

            yield return new WaitForSecondsRealtime(0.35f);
        }
        else
        {
            // Animate only the randomized roll.
            for (int i = 0; i < 12; i++)
            {
                inspirationRoll = Random.Range(1, 7);

                inspirationMessage =
                    "Rolling Inspiration... [" + inspirationRoll + "]";

                yield return new WaitForSecondsRealtime(0.07f);
            }
        }

        inspirationRoll = finalRoll;

        pendingInspirationBonus =
            finalRoll
            * Mathf.Clamp(inspirationSecondsPerPoint, 0f, 0.02f);

        inspirationMessage =
            (physicalRoll ? "You entered " : "You rolled ")
            + finalRoll + "! +"
            + Mathf.RoundToInt(pendingInspirationBonus * 1000f)
            + " ms timing allowance for your next attempt.";

        ClearMidiQueue();
        rollingInspiration = false;
    }

    // ---------------------------------------------------------------
    // ROUND CONTROLS
    // ---------------------------------------------------------------

    public void StartOrRetryRound()
    {
        if (!isActiveAndEnabled || busy
            || rollingInspiration || chuck == null)
        {
            return;
        }

        if (recruited)
        {
            ExitTrial();
            return;
        }

        if (!NpcReferencesAreValid())
        {
            instruction = "CHECK THE THREE NPC DRUM REFERENCES";
            feedback =
                "Assign three different NPC drums on DrumAudio. "
                + "Each needs an enabled Drum Hit Visual set to Manual.";
            return;
        }

        if (passed)
            round++;

        round = Mathf.Clamp(round, 0, patterns.Length - 1);
        StartCoroutine(RunRound());
    }

    void ExitTrial()
    {
        if (string.IsNullOrWhiteSpace(returnSceneName)
            || !Application.CanStreamedLevelBeLoaded(returnSceneName))
        {
            instruction = "RETURN SCENE NOT AVAILABLE";
            feedback =
                "Check Return Scene Name and the Build Profiles scene list.";

            Debug.LogError(feedback, this);
            return;
        }

        SceneManager.LoadScene(returnSceneName);
    }

    bool NpcReferencesAreValid()
    {
        if (npc1Drum == null || npc2Drum == null || npc3Drum == null)
            return false;

        if (npc1Drum == npc2Drum
            || npc1Drum == npc3Drum
            || npc2Drum == npc3Drum)
        {
            return false;
        }

        return
            npc1Drum.owner == DrumHitVisual.DrumOwner.Manual
            && npc2Drum.owner == DrumHitVisual.DrumOwner.Manual
            && npc3Drum.owner == DrumHitVisual.DrumOwner.Manual
            && npc1Drum.isActiveAndEnabled
            && npc2Drum.isActiveAndEnabled
            && npc3Drum.isActiveAndEnabled;
    }

    IEnumerator RunRound()
    {
        busy = true;
        listening = false;
        passed = false;

        ClearMidiQueue();

        correctHits = 0;
        extraHits = 0;
        result = "";
        feedback = "";

        currentPattern = patterns[round];
        matched = new bool[currentPattern.Length];

        secondsPerBeat =
            60f / Mathf.Clamp(beatsPerMinute, 40f, 100f);

        float baseTolerance = Mathf.Clamp(
            timingTolerance, 0.05f, secondsPerBeat * 0.45f
        );

        activeInspirationBonus = pendingInspirationBonus;
        pendingInspirationBonus = 0f;
        tolerance = baseTolerance + activeInspirationBonus;

        if (activeInspirationBonus > 0f)
        {
            inspirationMessage =
                "INSPIRED! +"
                + Mathf.RoundToInt(activeInspirationBonus * 1000f)
                + " ms timing allowance this attempt.";
        }
        else if (inspirationUsed)
        {
            inspirationMessage = "Your Inspiration has been spent.";
        }

        inputOffset = Mathf.Clamp(inputOffsetSeconds, 0f, 0.5f);

        yield return PlayPattern(
            currentPattern, "GUIDE'S TURN", null, true
        );

        DrumHitVisual[] npcDrums = { npc1Drum, npc2Drum, npc3Drum };

        string[] npcNames =
        {
            GetNpcName(npc1Name, 1),
            GetNpcName(npc2Name, 2),
            GetNpcName(npc3Name, 3)
        };

        int correctNpcIndex = round % npcDrums.Length;
        int wrongVariation = 0;

        for (int i = 0; i < npcDrums.Length; i++)
        {
            float[] npcPattern;

            if (i == correctNpcIndex)
                npcPattern = (float[])currentPattern.Clone();
            else
                npcPattern = MakeWrongPattern(wrongVariation++);

            yield return PlayPattern(
                npcPattern,
                npcNames[i].ToUpper() + "'S TURN",
                npcDrums[i],
                false
            );
        }

        instruction = "YOU'RE NEXT";
        feedback = "Repeat the GUIDE'S original rhythm.";

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, pauseBetweenTurns)
        );

        instruction = "GET READY - FOUR COUNT-IN CLICKS";
        feedback = "";

        float countInStart = Time.unscaledTime;
        playerStart = countInStart + 4f * secondsPerBeat;

        for (int i = 0; i < 4; i++)
        {
            float target = countInStart + i * secondsPerBeat;

            while (Time.unscaledTime < target)
                yield return null;

            feedback = "Count-in: " + (i + 1);
            PlayCountIn();
        }

        while (Time.unscaledTime < playerStart - tolerance)
            yield return null;

        ClearMidiQueue();
        lastLocalHitTime = float.NegativeInfinity;
        listening = true;

        while (Time.unscaledTime < playerStart)
            yield return null;

        feedback = "Your turn!";

        float lastTarget =
            currentPattern[currentPattern.Length - 1] * secondsPerBeat;

        float finishTime = playerStart + Mathf.Max(
            4f * secondsPerBeat,
            lastTarget + inputOffset + tolerance
        );

        while (Time.unscaledTime < finishTime)
        {
            int beat = Mathf.Clamp(
                Mathf.FloorToInt(
                    (Time.unscaledTime - playerStart) / secondsPerBeat
                ) + 1,
                1, 4
            );

            instruction = "YOUR TURN - BEAT " + beat;
            yield return null;
        }

        listening = false;

        if (activeInspirationBonus > 0f)
        {
            inspirationMessage =
                "Your Inspiration has been spent. The music is up to you now!";
            activeInspirationBonus = 0f;
        }

        int missed = currentPattern.Length - correctHits;
        int score = Mathf.RoundToInt(
            100f * correctHits / (currentPattern.Length + extraHits)
        );

        passed = score >= passingScore;

        result =
            "Score: " + score + "%"
            + " | On time: " + correctHits
            + " | Missed: " + missed
            + " | Extra/off-time: " + extraHits;

        if (passed && round == patterns.Length - 1)
        {
            BuildFestivalDrumPart();
            instruction = "AUDITION PASSED!";
            feedback = "Your bard plays the complete festival rhythm.";

            yield return PlayVictoryPerformance();

            recruited = true;
            instruction = "DRUMMER RECRUITED!";
            feedback =
                "\"You kept the rhythm through all that confusion! "
                + "I'll join your band at the festival.\"";
        }
        else if (passed)
        {
            instruction = "ROUND PASSED!";
            feedback = "\"You remembered my rhythm! Ready for the next one?\"";
        }
        else
        {
            instruction = "TRY THIS RHYTHM AGAIN";
            feedback =
                "\"Remember the guide's original rhythm, "
                + "not the other drummers' changes.\"";
        }

        ClearMidiQueue();
        busy = false;
    }

    string GetNpcName(string enteredName, int number)
    {
        return string.IsNullOrWhiteSpace(enteredName)
            ? "NPC " + number : enteredName;
    }

    IEnumerator PlayPattern(
        float[] pattern, string turnLabel,
        DrumHitVisual npcDrum, bool isGuide)
    {
        instruction = turnLabel;
        feedback = isGuide
            ? "Listen carefully. This is the correct rhythm."
            : "Remember the guide's original rhythm.";

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, pauseBetweenTurns)
        );

        float turnStart = Time.unscaledTime;

        for (int i = 0; i < pattern.Length; i++)
        {
            float target = turnStart + pattern[i] * secondsPerBeat;

            while (Time.unscaledTime < target)
                yield return null;

            if (isGuide)
                GuideDrumHit?.Invoke();
            else if (npcDrum != null)
                npcDrum.PlayHit();

            PlayHandDrum(
                DrumPitchForBeat(pattern[i]),
                DrumStrengthForBeat(pattern[i])
            );
        }

        while (Time.unscaledTime < turnStart + 4f * secondsPerBeat)
            yield return null;
    }

    float[] MakeWrongPattern(int variationIndex)
    {
        List<float> altered = new List<float>(currentPattern);

        if (variationIndex == 0)
        {
            altered.RemoveAt(1);
        }
        else
        {
            for (int slot = 1; slot < 8; slot += 2)
            {
                float extraBeat = slot * 0.5f;

                if (!altered.Contains(extraBeat))
                {
                    altered.Add(extraBeat);
                    break;
                }
            }
        }

        altered.Sort();
        return altered.ToArray();
    }

    // ---------------------------------------------------------------
    // SCORING
    // ---------------------------------------------------------------

    void HandleClap(float latency = 0f)
    {
        if (!listening)
            return;

        PlayerDrumHit?.Invoke();

        float clapTime =
            Time.unscaledTime - latency - playerStart - inputOffset;

        int closest = -1;
        float smallestDifference = float.MaxValue;
        float signedDifference = 0f;

        for (int i = 0; i < currentPattern.Length; i++)
        {
            if (matched[i])
                continue;

            float difference =
                clapTime - currentPattern[i] * secondsPerBeat;

            if (Mathf.Abs(difference) <= tolerance
                && Mathf.Abs(difference) < smallestDifference)
            {
                closest = i;
                smallestDifference = Mathf.Abs(difference);
                signedDifference = difference;
            }
        }

        if (closest >= 0)
        {
            matched[closest] = true;
            correctHits++;

            int milliseconds =
                Mathf.RoundToInt(Mathf.Abs(signedDifference) * 1000f);

            feedback = milliseconds < 60
                ? "Great timing!"
                : "Hit! " + milliseconds + " ms "
                    + (signedDifference > 0f ? "late" : "early");
        }
        else
        {
            extraHits++;
            feedback = "Extra or off-time hit";
        }
    }

    // ---------------------------------------------------------------
    // FESTIVAL DATA AND SOUND
    // ---------------------------------------------------------------

    void BuildFestivalDrumPart()
    {
        List<float> beats = new List<float>();
        List<float> strengths = new List<float>();
        int[] barOrder = { 0, 1, 2, 0 };

        for (int bar = 0; bar < barOrder.Length; bar++)
        {
            foreach (float beat in patterns[barOrder[bar]])
            {
                beats.Add(bar * 4f + beat);
                strengths.Add(DrumStrengthForBeat(beat));
            }
        }

        FestivalDrumBeats = beats.ToArray();
        FestivalDrumStrengths = strengths.ToArray();
        FestivalDrumBPM = 60f / secondsPerBeat;
        FestivalDrumLengthBeats = 16f;

        RhythmSaveData.DrumRhythm = new List<float>(beats);
        RhythmSaveData.DrumCompleted = true;
    }

    float DrumStrengthForBeat(float beat)
    {
        float local = Mathf.Repeat(beat, 4f);

        if (Mathf.Approximately(local, 0f)) return 0.95f;
        if (Mathf.Approximately(local, 2f)) return 0.8f;

        return Mathf.Approximately(local, Mathf.Round(local))
            ? 0.65f : 0.45f;
    }

    float DrumPitchForBeat(float beat)
    {
        float local = Mathf.Repeat(beat, 4f);
        return Mathf.Approximately(local, 0f)
            || Mathf.Approximately(local, 2f) ? 125f : 185f;
    }

    string Number(float value)
    {
        return value.ToString("0.0######", CultureInfo.InvariantCulture);
    }

    string ChuckArray(float[] values)
    {
        string[] entries = new string[values.Length];

        for (int i = 0; i < values.Length; i++)
            entries[i] = Number(values[i]);

        return "[" + string.Join(", ", entries) + "]";
    }

    string HandDrumCode()
    {
        return @"
            fun void tavernHit(float pitch, float strength)
            {
                SinOsc low => Gain mix => dac;
                SinOsc middle => mix;
                SinOsc high => mix;
                Noise hand => LPF soften => mix;

                pitch => low.freq;
                pitch * 1.59 => middle.freq;
                pitch * 2.14 => high.freq;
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

                    strength * attack => float level;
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
            }
        ";
    }

    void PlayHandDrum(float pitch, float strength)
    {
        if (!chuck.RunCode(
            HandDrumCode() + "tavernHit("
            + Number(pitch) + ", " + Number(strength) + ");"))
        {
            Debug.LogError("ChucK could not play the hand drum.", this);
        }
    }

    void PlayCountIn()
    {
        if (!chuck.RunCode(@"
            SinOsc tone => ADSR envelope => dac;
            700 => tone.freq;
            0.12 => tone.gain;
            envelope.set(2::ms, 35::ms, 0.15, 90::ms);
            envelope.keyOn();
            45::ms => now;
            envelope.keyOff();
            100::ms => now;
        "))
        {
            Debug.LogError("ChucK could not play the count-in.", this);
        }
    }

    IEnumerator PlayVictoryPerformance()
    {
        if (!HasFestivalDrumPart)
            yield break;

        float beatDuration = 60f / FestivalDrumBPM;
        float[] pitches = new float[FestivalDrumBeats.Length];

        for (int i = 0; i < pitches.Length; i++)
            pitches[i] = DrumPitchForBeat(FestivalDrumBeats[i]);

        string code =
            HandDrumCode()
            + ChuckArray(FestivalDrumBeats) + " @=> float beats[];\n"
            + ChuckArray(FestivalDrumStrengths) + " @=> float strengths[];\n"
            + ChuckArray(pitches) + " @=> float pitches[];\n"
            + Number(beatDuration) + "::second => dur beat;\n"
            + @"
                now => time beginning;
                for (0 => int i; i < beats.size(); i++)
                {
                    beginning + beats[i] * beat => now;
                    spork ~ tavernHit(pitches[i], strengths[i]);
                }
                beginning + 16 * beat => now;
                350::ms => now;
            ";

        if (!chuck.RunCode(code))
        {
            Debug.LogError("Could not start victory performance.", this);
            yield break;
        }

        if (bardPerformer != null)
        {
            bardStartingScale = bardPerformer.localScale;
            animatingBard = true;
        }

        float phraseDuration = FestivalDrumLengthBeats * beatDuration;
        float elapsed = 0f;
        int nextVisualHit = 0;

        while (elapsed < phraseDuration + 0.35f)
        {
            while (nextVisualHit < FestivalDrumBeats.Length
                && elapsed >= FestivalDrumBeats[nextVisualHit] * beatDuration)
            {
                PlayerDrumHit?.Invoke();
                nextVisualHit++;
            }

            int bar = Mathf.Clamp(
                Mathf.FloorToInt(elapsed / (4f * beatDuration)) + 1,
                1, 4
            );
            feedback = "Festival rhythm - bar " + bar + " of 4";

            if (bardPerformer != null && animatingBard)
            {
                float pulse = elapsed < phraseDuration
                    ? Mathf.Abs(Mathf.Sin(elapsed * Mathf.PI / beatDuration))
                    : 0f;

                bardPerformer.localScale = new Vector3(
                    bardStartingScale.x * (1f - pulse * 0.04f),
                    bardStartingScale.y * (1f + pulse * 0.08f),
                    bardStartingScale.z
                );
            }

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        RestoreBardScale();
    }

    void RestoreBardScale()
    {
        if (animatingBard && bardPerformer != null)
            bardPerformer.localScale = bardStartingScale;

        animatingBard = false;
    }

    // ---------------------------------------------------------------
    // INTERFACE
    // ---------------------------------------------------------------

    void OnGUI()
    {
        // Use a reference resolution so the controls fit laptop screens.
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousBackground = GUI.backgroundColor;
        bool previousEnabled = GUI.enabled;

        float scale = Mathf.Min(
            Screen.width / 1600f,
            Screen.height / 1000f
        );
        scale = Mathf.Max(0.1f, scale);

        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        float virtualWidth = Screen.width / scale;

        GUIStyle label = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            wordWrap = true
        };

        GUIStyle title = new GUIStyle(label)
        {
            fontSize = 36,
            fontStyle = FontStyle.Bold
        };

        GUIStyle button = new GUIStyle(GUI.skin.button)
        {
            fontSize = 25,
            wordWrap = true
        };

        GUIStyle small = new GUIStyle(label) { fontSize = 23 };
        GUIStyle gold = new GUIStyle(small);
        gold.normal.textColor = new Color(1f, 0.85f, 0.4f);

        if (panelTexture == null)
        {
            panelTexture = new Texture2D(1, 1);
            panelTexture.SetPixel(
                0, 0, new Color(0.05f, 0.05f, 0.05f, 0.80f)
            );
            panelTexture.Apply();
        }

        GUIStyle panel = new GUIStyle(GUI.skin.box)
        {
            padding = new RectOffset(24, 24, 16, 16)
        };
        panel.normal.background = panelTexture;

        float width = Mathf.Min(1400f, virtualWidth - 20f);

        GUILayout.BeginArea(
            new Rect((virtualWidth - width) / 2f, 10f,
                width, Screen.height / scale - 20f)
        );

        GUI.backgroundColor = Color.white;
        GUILayout.BeginVertical(panel);

        GUILayout.BeginHorizontal();
        GUILayout.Label("THE DRUM CIRCLE TRIAL", title);
        GUILayout.FlexibleSpace();
        GUILayout.Label(
            "Round " + (round + 1) + " / " + patterns.Length, label
        );
        GUILayout.EndHorizontal();

        GUILayout.Space(8);
        GUILayout.BeginHorizontal();

        GUI.enabled = previousEnabled && !busy && !rollingInspiration;

        string modeText =
            inputMode == TrialInputMode.KeyboardAndMicrophone
            ? "Input: Keyboard + Mic\nClick to switch"
            : "Input: Controller + MIDI\nClick to switch";

        bool modeClicked = GUILayout.Button(
            modeText, button,
            GUILayout.Width(400f), GUILayout.Height(65f)
        );

        GUI.enabled =
            previousEnabled && !busy && !rollingInspiration && chuck != null;

        string actionText = rollingInspiration
            ? "Rolling..."
            : busy ? "Performing..."
            : recruited ? "Exit Game"
            : passed ? "Next Rhythm"
            : "Start / Retry";

        bool startClicked = GUILayout.Button(
            actionText, button, GUILayout.Height(65f)
        );

        GUI.enabled = previousEnabled;
        GUILayout.EndHorizontal();

        if (inputMode == TrialInputMode.KeyboardAndMicrophone)
        {
            GUILayout.Label(
                "ENTER: start / next / exit   |   SPACE: drum   |   I: Inspiration",
                small
            );

            if (clapDetector == null || !clapDetector.isActiveAndEnabled)
            {
                GUILayout.Label(
                    "Microphone unavailable: add/enable BardClapDetector on DrumAudio.",
                    small
                );
            }
            else
            {
                enableMicrophoneClaps = GUILayout.Toggle(
                    enableMicrophoneClaps,
                    " Allow microphone clapping",
                    new GUIStyle(GUI.skin.toggle)
                    {
                        fontSize = 23
                    }
                );
            }
        }
        else
        {
            GUILayout.Label(
                "West / X: start   |   South / A: drum   |   North / Y: Inspiration",
                small
            );
            GUILayout.Label(
                midiStatus + " | Microphone scoring OFF.", small
            );
#if !ENABLE_INPUT_SYSTEM
            GUILayout.Label(
                "Gamepad buttons require Unity's new Input System. MIDI and mouse still work.",
                small
            );
#endif
        }

        GUILayout.Space(10);
        GUILayout.Label(instruction, label);

        if (!string.IsNullOrEmpty(feedback))
            GUILayout.Label(feedback, label);

        if (showRhythmHints && !recruited && !(busy && passed))
            GUILayout.Label(rhythmHints[round], small);

        if (!string.IsNullOrEmpty(result))
            GUILayout.Label(result, small);

        bool inspirationClicked = false;

        if (!recruited)
        {
            GUILayout.Space(10);
            GUILayout.Label(inspirationMessage, gold);

            bool canUseInspiration =
                previousEnabled
                && !busy
                && !rollingInspiration
                && !inspirationUsed
                && chuck != null;

            GUI.enabled = canUseInspiration;

            usePhysicalDice = GUILayout.Toggle(
                usePhysicalDice,
                " Use physical dice — enter your own d6 result",
                new GUIStyle(GUI.skin.toggle)
                {
                    fontSize = 23
                }
            );

            if (usePhysicalDice)
            {
                GUILayout.Label(
                    "Roll your real d6, then select its result:",
                    small
                );

                physicalDiceResult = Mathf.Clamp(physicalDiceResult, 1, 6);

                int selectedIndex = GUILayout.SelectionGrid(
                    physicalDiceResult - 1,
                    new string[] { "1", "2", "3", "4", "5", "6" },
                    6,
                    button,
                    GUILayout.Height(42f)
                );

                physicalDiceResult = selectedIndex + 1;

                GUILayout.Label(
                    "Selected roll: " + physicalDiceResult,
                    small
                );
            }

            string inspirationButtonText;

            if (rollingInspiration)
                inspirationButtonText = "Applying Inspiration...";
            else if (inspirationUsed)
                inspirationButtonText = "Inspiration Used";
            else if (usePhysicalDice)
                inspirationButtonText = "Use Roll: " + physicalDiceResult;
            else
                inspirationButtonText = "Roll Inspiration (d6)";

            inspirationClicked = GUILayout.Button(
                inspirationButtonText,
                button,
                GUILayout.Height(46f)
            );

            GUI.enabled = previousEnabled;
        }

        GUI.enabled = previousEnabled;
        GUILayout.EndVertical();
        GUILayout.EndArea();

        GUI.matrix = previousMatrix;
        GUI.backgroundColor = previousBackground;

        // Perform actions after the GUI layout is finished.
        if (modeClicked)
            ToggleInputMode();
        else if (inspirationClicked)
            StartCoroutine(RollBardicInspiration());
        else if (startClicked)
            StartOrRetryRound();
    }

    void OnDestroy()
    {
        if (clapDetector != null)
            clapDetector.ClapDetected -= HandleMicrophoneClap;

        CloseMidiInput();
        RestoreBardScale();

        if (panelTexture != null)
            Destroy(panelTexture);
    }
}