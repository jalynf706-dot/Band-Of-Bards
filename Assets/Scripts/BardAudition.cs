using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(ChuckSubInstance))]
[RequireComponent(typeof(BardClapDetector))]
public class BardAudition : MonoBehaviour
{
    [Header("Audition settings")]
    public float beatsPerMinute = 70f;
    public float timingTolerance = 0.35f;
    public float inputOffsetSeconds = 0.08f;

    [Range(0, 100)]
    public int passingScore = 60;

    [Header("NPC drums — in performance order")]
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

    // Beat positions start at zero:
    // 0 = beat 1, 0.5 = the AND after beat 1.
    private readonly float[][] patterns =
    {
        new float[] { 0f, 1f, 2f, 3f },
        new float[] { 0f, 1f, 3f },
        new float[] { 0f, 0.5f, 2f, 3f }
    };

    private readonly string[] rhythmHints =
    {
        "Correct rhythm: 1, 2, 3, 4",
        "Correct rhythm: 1, 2, rest on 3, 4",
        "Correct rhythm: 1, AND after 1, 3, 4"
    };

    private ChuckSubInstance chuck;
    private BardClapDetector detector;

    private int round;
    private int correctHits;
    private int extraHits;

    private bool busy;
    private bool listening;
    private bool passed;
    private bool recruited;

    public bool IsRecruited => recruited;
    public bool IsPlayerTurn => listening;

    public event System.Action GuideDrumHit;
    public event System.Action PlayerDrumHit;

    private float secondsPerBeat;
    private float tolerance;
    private float inputOffset;
    private float playerStart;

    private float[] currentPattern;
    private bool[] matched;

    private string instruction =
        "Listen to the guide, then watch the other drummers.";

    private string feedback =
        "Only one NPC will copy the rhythm correctly. "
        + "On your turn, clap the GUIDE'S original rhythm.";

    private string result = "";

    void Start()
    {
        chuck = GetComponent<ChuckSubInstance>();
        detector = GetComponent<BardClapDetector>();

        detector.ClapDetected += HandleClap;
    }

    void Update()
    {
        // Enter controls the trial button.
        // Rhythm input remains microphone clapping.
        if (busy || chuck == null)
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
#elif ENABLE_LEGACY_INPUT_MANAGER
        confirmPressed =
            Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif

        if (confirmPressed)
            StartOrRetryRound();
    }

    public void StartOrRetryRound()
    {
        if (!isActiveAndEnabled || busy || chuck == null)
            return;

        // Once recruited, wait for the player to choose Exit Game.
        if (recruited)
        {
            ExitTrial();
            return;
        }

        if (!NpcReferencesAreValid())
        {
            instruction = "NPC DRUM REFERENCES NEED ATTENTION";
            feedback =
                "Assign three different NPC Drum Hit Visual components "
                + "on DrumAudio. Set each NPC's Owner to Manual.";

            return;
        }

        if (passed)
            round++;

        round = Mathf.Clamp(round, 0, patterns.Length - 1);

        StartCoroutine(RunRound());
    }

    void ExitTrial()
    {
        if (string.IsNullOrWhiteSpace(returnSceneName))
        {
            Debug.LogError(
                "Assign a Return Scene Name on Bard Audition.",
                this
            );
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

        correctHits = 0;
        extraHits = 0;
        result = "";
        feedback = "";

        // NPC variations never modify this scoring pattern.
        currentPattern = patterns[round];
        matched = new bool[currentPattern.Length];

        secondsPerBeat =
            60f / Mathf.Clamp(beatsPerMinute, 40f, 100f);

        tolerance = Mathf.Clamp(
            timingTolerance,
            0.05f,
            secondsPerBeat * 0.45f
        );

        inputOffset = Mathf.Clamp(
            inputOffsetSeconds,
            0f,
            0.5f
        );

        // 1. Guide demonstrates the correct rhythm.
        yield return StartCoroutine(
            PlayPattern(
                currentPattern,
                "GUIDE'S TURN",
                null,
                true
            )
        );

        // 2. All three NPCs perform.
        // A different NPC is correct in each round.
        int correctNpcIndex = round % 3;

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

        int wrongVariation = 0;

        for (int npcIndex = 0; npcIndex < 3; npcIndex++)
        {
            float[] npcPattern;

            if (npcIndex == correctNpcIndex)
            {
                npcPattern = (float[])currentPattern.Clone();
            }
            else
            {
                npcPattern = MakeWrongPattern(wrongVariation);
                wrongVariation++;
            }

            yield return StartCoroutine(
                PlayPattern(
                    npcPattern,
                    npcNames[npcIndex].ToUpper() + "'S TURN",
                    npcDrums[npcIndex],
                    false
                )
            );
        }

        // 3. Prepare the player.
        instruction = "YOU'RE NEXT";
        feedback = "Clap the GUIDE'S original rhythm.";

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, pauseBetweenTurns)
        );

        instruction = "GET READY — FOUR COUNT-IN CLICKS";
        feedback = "";

        float countInStart = Time.unscaledTime;
        playerStart = countInStart + 4f * secondsPerBeat;

        for (int i = 0; i < 4; i++)
        {
            float target =
                countInStart + i * secondsPerBeat;

            while (Time.unscaledTime < target)
                yield return null;

            feedback = "Count-in: " + (i + 1);
            PlaySound(700);
        }

        // Allow a slightly early first clap.
        while (Time.unscaledTime < playerStart - tolerance)
            yield return null;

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

        // Keep playback silent during the player's turn.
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

            instruction = "YOUR TURN — BEAT " + beat;
            yield return null;
        }

        listening = false;

        // 4. Score the player's attempt.
        int missed = currentPattern.Length - correctHits;

        int score = Mathf.RoundToInt(
            100f * correctHits
            / (currentPattern.Length + extraHits)
        );

        passed = score >= passingScore;

        result = "Score: " + score + "%\n"
            + "On time: " + correctHits
            + "   Missed: " + missed
            + "   Extra/off-time: " + extraHits;

        if (passed && round == patterns.Length - 1)
        {
            RhythmSaveData.DrumRhythm =
                new List<float>(currentPattern);

            RhythmSaveData.FestivalBPM =
                60f / secondsPerBeat;

            RhythmSaveData.DrumCompleted = true;

            instruction = "AUDITION PASSED!";
            feedback = "Listen to your victory drum solo.";

            yield return StartCoroutine(PlayDrumFinisher());

            recruited = true;

            instruction = "DRUMMER RECRUITED!";
            feedback =
                "\"Now THAT was a performance. I'm joining your band!\"";

            // Stay here so the player can read the dialogue.
            // Exit Game or Enter will return to the overworld.
        }
        else if (passed)
        {
            instruction = "ROUND PASSED!";
            feedback =
                "\"You remembered my rhythm! Ready for the next one?\"";
        }
        else
        {
            RhythmSaveData.DrumCompleted = false;

            instruction = "TRY THIS RHYTHM AGAIN";
            feedback =
                "\"Remember my original rhythm, "
                + "not the other drummers' changes.\"";
        }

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
            : "Listen carefully. Remember the guide's rhythm.";

        // Silent pause, not a count-in.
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
            {
                GuideDrumHit?.Invoke();
            }
            else if (npcDrum != null)
            {
                npcDrum.PlayHit();
            }

            PlaySound(150);
        }

        // Complete the full four-beat bar.
        while (Time.unscaledTime < turnStart + 4f * secondsPerBeat)
            yield return null;
    }

    float[] MakeWrongPattern(int variationIndex)
    {
        List<float> altered =
            new List<float>(currentPattern);

        if (variationIndex == 0)
        {
            // Leave out the second hit.
            altered.RemoveAt(1);
        }
        else
        {
            // Add an extra offbeat.
            // None of the current correct patterns uses 1.5.
            altered.Add(1.5f);
        }

        altered.Sort();
        return altered.ToArray();
    }

    void HandleClap()
    {
        if (!listening)
            return;

        // Animate every attempted player hit.
        PlayerDrumHit?.Invoke();

        float clapTime =
            Time.unscaledTime - playerStart - inputOffset;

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
            feedback = "Extra or off-time clap";
        }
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

    void PlaySound(int frequency)
    {
        bool started;

        if (frequency == 150)
        {
            started = chuck.RunCode(
                HandDrumCode() + @"
                    tavernHit(135.0, 0.9);
                "
            );
        }
        else
        {
            started = chuck.RunCode(@"
                SinOsc tone => ADSR envelope => dac;
                " + frequency + @" => tone.freq;
                0.12 => tone.gain;

                envelope.set(
                    2::ms, 35::ms, 0.15, 90::ms
                );

                envelope.keyOn();
                45::ms => now;

                envelope.keyOff();
                100::ms => now;
            ");
        }

        if (!started)
            Debug.LogError("ChucK could not play an audition sound.");
    }

    IEnumerator PlayDrumFinisher()
    {
        bool started = chuck.RunCode(
            HandDrumCode() + @"
                [
                    0.0, 0.5, 1.0, 1.5, 1.75,
                    2.0, 3.0, 3.5,
                    4.0, 4.75, 5.0, 5.5,
                    6.0, 6.25, 6.5, 7.0, 8.0
                ] @=> float beats[];

                400::ms => dur beat;
                now => time beginning;

                for (0 => int i; i < beats.size(); i++)
                {
                    beginning + beats[i] * beat => time target;
                    target => now;

                    195.0 => float pitch;
                    0.60 => float strength;

                    if (i % 3 == 0)
                    {
                        125.0 => pitch;
                        1.0 => strength;
                    }

                    if (i == beats.size() - 1)
                    {
                        105.0 => pitch;
                        1.15 => strength;
                    }

                    spork ~ tavernHit(pitch, strength);
                }

                350::ms => now;
            "
        );

        if (!started)
        {
            Debug.LogError("Could not start the hand-drum finisher.");
            yield break;
        }

        Vector3 originalScale = bardPerformer != null
            ? bardPerformer.localScale
            : Vector3.one;

        float elapsed = 0f;

        while (elapsed < 4f)
        {
            elapsed += Time.unscaledDeltaTime;

            if (bardPerformer != null)
            {
                float pulse = elapsed < 3.5f
                    ? Mathf.Abs(
                        Mathf.Sin(elapsed * Mathf.PI / 0.4f)
                    )
                    : 0f;

                bardPerformer.localScale = new Vector3(
                    originalScale.x * (1f - pulse * 0.04f),
                    originalScale.y * (1f + pulse * 0.08f),
                    originalScale.z
                );
            }

            yield return null;
        }

        if (bardPerformer != null)
            bardPerformer.localScale = originalScale;
    }

    void OnGUI()
    {
        GUIStyle label = new GUIStyle(GUI.skin.label);
        label.fontSize = 18;
        label.wordWrap = true;

        GUIStyle title = new GUIStyle(label);
        title.fontSize = 21;
        title.fontStyle = FontStyle.Bold;

        GUIStyle button = new GUIStyle(GUI.skin.button);
        button.fontSize = 17;

        GUIStyle panel = new GUIStyle(GUI.skin.box);
        panel.padding = new RectOffset(16, 16, 10, 10);

        float width = Mathf.Min(960f, Screen.width - 20f);
        float left = (Screen.width - width) / 2f;

        GUILayout.BeginArea(
            new Rect(left, 10f, width, Screen.height - 20f)
        );

        Color previousBackground = GUI.backgroundColor;

        GUI.backgroundColor = new Color(0.45f, 0.45f, 0.45f, 1f);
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

        string buttonText;

        if (busy)
            buttonText = "Performing...";
        else if (recruited)
            buttonText = "Exit Game";
        else if (passed)
            buttonText = "Next Rhythm";
        else
            buttonText = "Start / Retry";

        bool previousEnabled = GUI.enabled;
        GUI.enabled = previousEnabled && !busy && chuck != null;

        if (GUILayout.Button(
            buttonText,
            button,
            GUILayout.Width(170f),
            GUILayout.Height(32f)))
        {
            StartOrRetryRound();
        }

        GUI.enabled = previousEnabled;

        GUILayout.EndHorizontal();
        GUILayout.Space(4);

        GUILayout.Label(instruction, label);

        if (!string.IsNullOrEmpty(feedback))
            GUILayout.Label(feedback, label);

        if (showRhythmHints && !recruited && !(busy && passed))
            GUILayout.Label(rhythmHints[round], label);

        if (!string.IsNullOrEmpty(result))
        {
            GUILayout.Label(
                result.Replace("\n", "    |    "),
                label
            );
        }

        if (!busy)
        {
            GUILayout.Label(
                recruited
                    ? "Press ENTER or click Exit Game to return to the overworld."
                    : "Press ENTER or click the button.",
                label
            );
        }

        GUILayout.EndVertical();
        GUILayout.EndArea();
    }

    void OnDestroy()
    {
        if (detector != null)
            detector.ClapDetected -= HandleClap;
    }
}