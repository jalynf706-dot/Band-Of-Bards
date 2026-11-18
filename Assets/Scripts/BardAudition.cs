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
    [Header("Audition settings")]
    public float beatsPerMinute = RhythmSaveData.BPM;
    public float timingTolerance = 0.35f;

    [Tooltip("Input latency compensation. Start at 0 to 0.02 for MIDI.")]
    public float inputOffsetSeconds = 0.02f;

    [Range(0, 100)]
    public int passingScore = 60;

    [Header("MIDI input")]
    [Tooltip("Leave empty to prefer a Simmons device, otherwise use the first available device.")]
    public string midiDeviceName = "";

    [Tooltip("The MIDI note number that counts as a drum hit.")]
    public int target_midi_note = 41;

    [Header("MIDI hit filtering")]
    [Range(1, 127)]
    public int minimumMidiVelocity = 25;

    [Tooltip("Ignore another MIDI hit this soon after an accepted hit.")]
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

    // Zero-based beat positions:
    // 0 = beat 1; 0.5 = the AND after beat 1.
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

    private Texture2D panelTexture;
    private ChuckSubInstance chuck;
    private MidiInputDevice midiInput;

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

    private string instruction =
        "Listen to the guide, then watch the other drummers.";

    private string feedback =
        "Only one NPC copies the rhythm correctly. "
        + "On your turn, hit the GUIDE'S original rhythm on the drum.";

    private string result = "";

    void Start()
    {
        chuck = GetComponent<ChuckSubInstance>();
        OpenMidiInput();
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
                Debug.LogWarning(
                    "No MIDI input devices found. Keyboard/gamepad still work.",
                    this
                );
                return;
            }

            if (!string.IsNullOrWhiteSpace(midiDeviceName))
            {
                midiInput = MidiInputDevice.GetByName(midiDeviceName);
            }
            else
            {
                // Prefer the Simmons kit instead of assuming it is
                // always device number 1.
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

            Debug.Log(
                "Listening for MIDI note " + target_midi_note
                + " on " + midiInput.Name,
                this
            );
        }
        catch (System.Exception ex)
        {
            CloseMidiInput();

            Debug.LogError(
                "Could not open MIDI input: " + ex.Message,
                this
            );
        }
    }

    // MIDI callbacks run on a background thread.
    // Only queue data here; Unity-side filtering happens in Update.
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

    // ---------------------------------------------------------------
    // INPUT
    // ---------------------------------------------------------------

    void Update()
    {
        if (chuck == null)
            return;

        bool confirmPressed = false;

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            confirmPressed =
                keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame;
        }

        if (Gamepad.current != null &&
            Gamepad.current.buttonWest.wasPressedThisFrame)
        {
            confirmPressed = true;
        }

        if (listening)
        {
            bool drumPressed = false;

            if (keyboard != null &&
                keyboard.spaceKey.wasPressedThisFrame)
            {
                drumPressed = true;
            }

            if (Gamepad.current != null &&
                Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                drumPressed = true;
            }

            if (drumPressed)
                HandleClap();
        }

#elif ENABLE_LEGACY_INPUT_MANAGER
        confirmPressed =
            Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter);

        if (listening && Input.GetKeyDown(KeyCode.Space))
            HandleClap();
#endif

        while (midiHits.TryDequeue(out MidiHit hit))
        {
            if (hit.note != target_midi_note)
                continue;

            lastMidiVelocity = hit.velocity;

            // Ignore light rebounds or accidental soft triggers.
            if (hit.velocity < Mathf.Clamp(minimumMidiVelocity, 1, 127))
            {
                ignoredSoftMidiHits++;
                continue;
            }

            // Compare event arrival times rather than frame times.
            double hitTime =
                hit.ticks
                / (double)System.Diagnostics.Stopwatch.Frequency;

            double minimumGap = Mathf.Clamp(
                midiRetriggerSeconds,
                0f,
                0.25f
            );

            if (hitTime - lastAcceptedMidiTime < minimumGap)
            {
                ignoredDuplicateMidiHits++;
                continue;
            }

            // Rejected hits do not extend the lockout.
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
            else if (!busy)
            {
                confirmPressed = true;
            }
        }

        if (confirmPressed && !busy)
            StartOrRetryRound();
    }

    public void StartOrRetryRound()
    {
        if (!isActiveAndEnabled || busy || chuck == null)
            return;

        if (recruited)
        {
            ExitTrial();
            return;
        }

        if (!NpcReferencesAreValid())
        {
            instruction = "CHECK THE THREE NPC DRUM REFERENCES";

            feedback =
                "On DrumAudio, assign three different NPC drums. "
                + "Each must have an enabled Drum Hit Visual "
                + "with Owner set to Manual.";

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
                "Check Return Scene Name and add that scene "
                + "to your active Build Profiles scene list.";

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
            return false;

        return
            npc1Drum.owner == DrumHitVisual.DrumOwner.Manual
            && npc2Drum.owner == DrumHitVisual.DrumOwner.Manual
            && npc3Drum.owner == DrumHitVisual.DrumOwner.Manual
            && npc1Drum.isActiveAndEnabled
            && npc2Drum.isActiveAndEnabled
            && npc3Drum.isActiveAndEnabled;
    }

    // ---------------------------------------------------------------
    // ROUND FLOW
    // ---------------------------------------------------------------

    IEnumerator RunRound()
    {
        busy = true;
        listening = false;
        passed = false;

        while (midiHits.TryDequeue(out _)) { }

        correctHits = 0;
        extraHits = 0;
        result = "";
        feedback = "";

        currentPattern = patterns[round];
        matched = new bool[currentPattern.Length];

        secondsPerBeat =
            60f / Mathf.Clamp(beatsPerMinute, 40f, 100f);

        // Forgiving timing for both quarters and eighths.
        tolerance = Mathf.Clamp(
            timingTolerance,
            0.05f,
            secondsPerBeat * 0.45f
        );

        inputOffset = Mathf.Clamp(inputOffsetSeconds, 0f, 0.5f);

        yield return PlayPattern(
            currentPattern,
            "GUIDE'S TURN",
            null,
            true
        );

        DrumHitVisual[] npcDrums =
        {
            npc1Drum,
            npc2Drum,
            npc3Drum
        };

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
            {
                npcPattern = (float[])currentPattern.Clone();
            }
            else
            {
                npcPattern = MakeWrongPattern(wrongVariation);
                wrongVariation++;
            }

            yield return PlayPattern(
                npcPattern,
                npcNames[i].ToUpper() + "'S TURN",
                npcDrums[i],
                false
            );
        }

        instruction = "YOU'RE NEXT";
        feedback = "Hit the GUIDE'S original rhythm on the drum.";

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

        while (midiHits.TryDequeue(out _)) { }

        listening = true;

        while (Time.unscaledTime < playerStart)
            yield return null;

        feedback = "Your turn!";

        float lastTarget =
            currentPattern[currentPattern.Length - 1]
            * secondsPerBeat;

        float finishTime = playerStart + Mathf.Max(
            4f * secondsPerBeat,
            lastTarget + inputOffset + tolerance
        );

        while (Time.unscaledTime < finishTime)
        {
            int beat = Mathf.Clamp(
                Mathf.FloorToInt(
                    (Time.unscaledTime - playerStart)
                    / secondsPerBeat
                ) + 1,
                1,
                4
            );

            instruction = "YOUR TURN - BEAT " + beat;
            yield return null;
        }

        listening = false;

        int missed = currentPattern.Length - correctHits;

        int score = Mathf.RoundToInt(
            100f * correctHits
            / (currentPattern.Length + extraHits)
        );

        passed = score >= passingScore;

        result =
            "Score: " + score + "%"
            + "    |    On time: " + correctHits
            + "    Missed: " + missed
            + "    Extra/off-time: " + extraHits;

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
            feedback =
                "\"You remembered my rhythm! Ready for the next one?\"";
        }
        else
        {
            instruction = "TRY THIS RHYTHM AGAIN";
            feedback =
                "\"Remember the guide's original rhythm, "
                + "not the other drummers' changes.\"";
        }

        while (midiHits.TryDequeue(out _)) { }

        busy = false;
    }

    string GetNpcName(string enteredName, int number)
    {
        return string.IsNullOrWhiteSpace(enteredName)
            ? "NPC " + number
            : enteredName;
    }

    IEnumerator PlayPattern(
        float[] pattern,
        string turnLabel,
        DrumHitVisual npcDrum,
        bool isGuide)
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
            float target =
                turnStart + pattern[i] * secondsPerBeat;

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

    // latency compensates for time spent waiting in the MIDI queue.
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

            int milliseconds = Mathf.RoundToInt(
                Mathf.Abs(signedDifference) * 1000f
            );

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
    // FESTIVAL DATA
    // ---------------------------------------------------------------

    void BuildFestivalDrumPart()
    {
        List<float> beats = new List<float>();
        List<float> strengths = new List<float>();

        int[] barOrder = { 0, 1, 2, 0 };

        for (int bar = 0; bar < barOrder.Length; bar++)
        {
            float[] pattern = patterns[barOrder[bar]];

            foreach (float beat in pattern)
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
        float localBeat = Mathf.Repeat(beat, 4f);

        if (Mathf.Approximately(localBeat, 0f))
            return 0.95f;

        if (Mathf.Approximately(localBeat, 2f))
            return 0.8f;

        bool offbeat = !Mathf.Approximately(
            localBeat,
            Mathf.Round(localBeat)
        );

        return offbeat ? 0.45f : 0.65f;
    }

    float DrumPitchForBeat(float beat)
    {
        float localBeat = Mathf.Repeat(beat, 4f);

        return Mathf.Approximately(localBeat, 0f)
            || Mathf.Approximately(localBeat, 2f)
            ? 125f
            : 185f;
    }

    string Number(float value)
    {
        return value.ToString(
            "0.0######",
            CultureInfo.InvariantCulture
        );
    }

    string ChuckArray(float[] values)
    {
        string[] entries = new string[values.Length];

        for (int i = 0; i < values.Length; i++)
            entries[i] = Number(values[i]);

        return "[" + string.Join(", ", entries) + "]";
    }

    // ---------------------------------------------------------------
    // SOUND
    // ---------------------------------------------------------------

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

                    0.32 * level * Math.exp(-t / 0.065)
                        => low.gain;
                    0.17 * level * Math.exp(-t / 0.035)
                        => middle.gain;
                    0.09 * level * Math.exp(-t / 0.022)
                        => high.gain;
                    0.18 * level * Math.exp(-t / 0.008)
                        => hand.gain;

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
        bool started = chuck.RunCode(
            HandDrumCode()
            + "tavernHit("
            + Number(pitch) + ", "
            + Number(strength) + ");"
        );

        if (!started)
            Debug.LogError("ChucK could not play the hand drum.", this);
    }

    void PlayCountIn()
    {
        bool started = chuck.RunCode(@"
            SinOsc tone => ADSR envelope => dac;

            700 => tone.freq;
            0.12 => tone.gain;

            envelope.set(2::ms, 35::ms, 0.15, 90::ms);
            envelope.keyOn();
            45::ms => now;
            envelope.keyOff();
            100::ms => now;
        ");

        if (!started)
            Debug.LogError("ChucK could not play the count-in.", this);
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
            + ChuckArray(FestivalDrumBeats)
            + " @=> float beats[];\n"
            + ChuckArray(FestivalDrumStrengths)
            + " @=> float strengths[];\n"
            + ChuckArray(pitches)
            + " @=> float pitches[];\n"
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

        bool started = chuck.RunCode(code);

        if (!started)
        {
            Debug.LogError(
                "ChucK could not start the victory performance.",
                this
            );
            yield break;
        }

        if (bardPerformer != null)
        {
            bardStartingScale = bardPerformer.localScale;
            animatingBard = true;
        }

        float phraseDuration =
            FestivalDrumLengthBeats * beatDuration;

        float elapsed = 0f;
        int nextVisualHit = 0;

        while (elapsed < phraseDuration + 0.35f)
        {
            while (nextVisualHit < FestivalDrumBeats.Length
                && elapsed >=
                    FestivalDrumBeats[nextVisualHit] * beatDuration)
            {
                PlayerDrumHit?.Invoke();
                nextVisualHit++;
            }

            int bar = Mathf.Clamp(
                Mathf.FloorToInt(elapsed / (4f * beatDuration)) + 1,
                1,
                4
            );

            feedback = "Festival rhythm - bar " + bar + " of 4";

            if (bardPerformer != null && animatingBard)
            {
                float pulse = elapsed < phraseDuration
                    ? Mathf.Abs(
                        Mathf.Sin(elapsed * Mathf.PI / beatDuration)
                    )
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
        GUIStyle label = new GUIStyle(GUI.skin.label)
        {
            fontSize = 45,
            wordWrap = true
        };

        GUIStyle title = new GUIStyle(label)
        {
            fontSize = 50,
            fontStyle = FontStyle.Bold
        };

        GUIStyle button = new GUIStyle(GUI.skin.button)
        {
            fontSize = 35
        };

        GUIStyle panel = new GUIStyle(GUI.skin.box)
        {
            padding = new RectOffset(30, 30, 20, 20)
        };

        if (panelTexture == null)
        {
            panelTexture = new Texture2D(1, 1);
            panelTexture.SetPixel(
                0,
                0,
                new Color(0.05f, 0.05f, 0.05f, 0.80f)
            );
            panelTexture.Apply();
        }

        panel.normal.background = panelTexture;

        float width = Mathf.Min(1400f, Screen.width - 20f);
        float left = (Screen.width - width) / 2f;

        GUILayout.BeginArea(
            new Rect(left, 0f, width, Screen.height - 20f)
        );

        Color previousBackground = GUI.backgroundColor;

        GUI.backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.95f);
        GUILayout.BeginVertical(panel);
        GUI.backgroundColor = previousBackground;

        GUILayout.BeginHorizontal();

        GUILayout.Label("THE DRUM CIRCLE TRIAL", title);
        GUILayout.FlexibleSpace();

        GUILayout.Label(
            "Round " + (round + 1) + " / " + patterns.Length,
            label
        );

        GUILayout.Space(15);

        string buttonText = busy
            ? "Performing..."
            : recruited
                ? "Exit Game"
                : passed
                    ? "Next Rhythm"
                    : "Start / Retry";

        bool previousEnabled = GUI.enabled;
        GUI.enabled = previousEnabled && !busy && chuck != null;

        bool clicked = GUILayout.Button(
            buttonText,
            button,
            GUILayout.Width(225f),
            GUILayout.Height(50f)
        );

        GUI.enabled = previousEnabled;

        GUILayout.EndHorizontal();
        GUILayout.Space(40);

        GUILayout.Label(instruction, label);

        if (!string.IsNullOrEmpty(feedback))
            GUILayout.Label(feedback, label);

        if (showRhythmHints && !recruited && !(busy && passed))
            GUILayout.Label(rhythmHints[round], label);

        if (!string.IsNullOrEmpty(result))
            GUILayout.Label(result, label);

        if (!busy)
        {
            GUILayout.Label(
                recruited
                    ? "Press ENTER, controller X, or hit the drum to exit."
                    : "Press ENTER, controller X, or hit the drum to start.",
                label
            );
        }

        GUILayout.EndVertical();
        GUILayout.EndArea();

        if (clicked)
            StartOrRetryRound();
    }

    void OnDestroy()
    {
        CloseMidiInput();
        RestoreBardScale();

        if (panelTexture != null)
            Destroy(panelTexture);
    }
}