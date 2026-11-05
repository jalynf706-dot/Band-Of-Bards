using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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

    [Header("Main drummer")]
    [Tooltip("Optional visual Transform for the dwarf.")]
    public Transform leadDrummerPerformer;

    [Tooltip("Leave OFF if another script already animates the dwarf.")]
    public bool animateLeadDrummer = false;

    [Header("Other NPCs — assign in turn order")]
    public Transform npc1Performer;
    public Transform npc2Performer;
    public Transform npc3Performer;

    public string npc1Name = "Player 1";
    public string npc2Name = "Player 2";
    public string npc3Name = "Player 3";

    [Header("Drumming animation")]
    [Range(0.05f, 0.2f)]
    public float npcPulseSeconds = 0.15f;

    [Range(0f, 0.2f)]
    public float npcPulseAmount = 0.08f;

    [Header("Victory performance")]
    public Transform bardPerformer;

    [Header("Input")]
    [Tooltip("Disable when controller or electronic-drum input is active.")]
    public bool acceptMicrophoneInput = true;

    [Header("Help")]
    public bool showRhythmHints = false;

    [Header("Scene")]
    public string returnSceneName = "OverWorld";

    // Beat positions begin at zero.
    // 0 = beat 1. 0.5 = the AND after beat 1.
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

    // Existing visual scripts can still read this.
    public bool IsRecruited => recruited;

    // Input scripts can check these.
    public bool IsPlayerTurn => listening;
    public bool IsBusy => busy;

    // Optional event for teammates to connect player hit visuals.
    // Fires for each submitted hit during the scoring window,
    // including hits that are off-time.
    public event System.Action PlayerHitSubmitted;

    private float secondsPerBeat;
    private float tolerance;
    private float inputOffset;
    private float playerStart;

    private float[] currentPattern;
    private bool[] matched;

    private string instruction =
        "Remember the dwarf's rhythm as it travels around the circle.";

    private string feedback =
        "The other players may make mistakes. Copy the dwarf!";

    private string result = "";

    void Start()
    {
        chuck = GetComponent<ChuckSubInstance>();
        detector = GetComponent<BardClapDetector>();

        detector.ClapDetected += HandleClap;
    }

    // Can also be called by a controller script or UI button.
    public void StartOrRetryRound()
    {
        if (!isActiveAndEnabled || busy || chuck == null)
            return;

        if (recruited)
        {
            round = 0;
            recruited = false;
        }
        else if (passed)
        {
            round++;
        }

        round = Mathf.Clamp(round, 0, patterns.Length - 1);

        StartCoroutine(RunRound());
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

        // This remains the correct pattern for scoring.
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

        // 1. The dwarf demonstrates the correct rhythm.
        instruction = "LISTEN TO THE DWARF";
        feedback = "This is the correct rhythm. Remember it.";

        yield return new WaitForSecondsRealtime(1f);

        Transform leadVisual = animateLeadDrummer
            ? leadDrummerPerformer
            : null;

        yield return StartCoroutine(
            PlayPattern(
                currentPattern,
                leadVisual,
                "LISTEN TO THE DWARF",
                "Remember this original rhythm."
            )
        );

        // 2. Three NPCs play incorrect copies.
        // Each turn lasts four beats with no count-in.
        yield return StartCoroutine(
            PlayPattern(
                MakeNpcPattern(0),
                npc1Performer,
                npc1Name.ToUpper() + "'S TURN",
                "Keep the dwarf's original rhythm in mind."
            )
        );

        yield return StartCoroutine(
            PlayPattern(
                MakeNpcPattern(1),
                npc2Performer,
                npc2Name.ToUpper() + "'S TURN",
                "Keep the dwarf's original rhythm in mind."
            )
        );

        yield return StartCoroutine(
            PlayPattern(
                MakeNpcPattern(2),
                npc3Performer,
                npc3Name.ToUpper() + "'S TURN",
                "Keep the dwarf's original rhythm in mind."
            )
        );

        // 3. Count in the human player.
        instruction = "GET READY — COPY THE DWARF";
        feedback = "Four count-in clicks.";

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

        // Accept a slightly early first hit.
        while (Time.unscaledTime < playerStart - tolerance)
            yield return null;

        listening = true;

        while (Time.unscaledTime < playerStart)
            yield return null;

        feedback = "Your turn! Play the ORIGINAL rhythm.";

        float lastTarget =
            currentPattern[currentPattern.Length - 1]
            * secondsPerBeat;

        // Reserve room for supported input latency compensation.
        float finishTime = playerStart + Mathf.Max(
            4f * secondsPerBeat,
            lastTarget + 0.5f + tolerance
        );

        // Remain silent while listening to the player.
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

        // 4. Score against the dwarf's original pattern.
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

            // Briefly display the result before returning.
            yield return new WaitForSecondsRealtime(1f);

            if (!string.IsNullOrEmpty(returnSceneName))
                SceneManager.LoadScene(returnSceneName);
        }
        else if (passed)
        {
            instruction = "ROUND PASSED!";
            feedback = "\"Nice! Try this next rhythm.\"";
        }
        else
        {
            RhythmSaveData.DrumCompleted = false;

            instruction = "TRY THIS RHYTHM AGAIN";
            feedback =
                "\"Remember my rhythm, not the other players' mistakes.\"";
        }

        busy = false;
    }

    IEnumerator PlayPattern(
        float[] pattern,
        Transform performer,
        string turnInstruction,
        string turnFeedback)
    {
        instruction = turnInstruction;
        feedback = turnFeedback;

        float turnStart = Time.unscaledTime;

        for (int i = 0; i < pattern.Length; i++)
        {
            float target =
                turnStart + pattern[i] * secondsPerBeat;

            while (Time.unscaledTime < target)
                yield return null;

            PlaySound(150);

            if (performer != null)
                StartCoroutine(PulsePerformer(performer));
        }

        // Complete the whole four-beat bar, including rests.
        while (Time.unscaledTime < turnStart + 4f * secondsPerBeat)
            yield return null;
    }

    float[] MakeNpcPattern(int npcIndex)
    {
        // Copy the pattern so NPC errors cannot alter scoring.
        List<float> variation =
            new List<float>(currentPattern);

        switch (npcIndex)
        {
            case 0:
                // First NPC misses the second hit.
                if (variation.Count > 1)
                    variation.RemoveAt(1);
                break;

            case 1:
                // Second NPC plays the final hit early.
                if (variation.Count > 0)
                {
                    int last = variation.Count - 1;

                    variation[last] = Mathf.Max(
                        0f,
                        variation[last] - 0.25f
                    );
                }
                break;

            case 2:
                // Third NPC adds an extra offbeat.
                // The existing correct patterns do not use 1.5.
                variation.Add(1.5f);
                break;
        }

        variation.Sort();
        return variation.ToArray();
    }

    IEnumerator PulsePerformer(Transform performer)
    {
        Vector3 originalScale = performer.localScale;

        float duration =
            Mathf.Clamp(npcPulseSeconds, 0.05f, 0.2f);

        float amount =
            Mathf.Clamp(npcPulseAmount, 0f, 0.2f);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (performer == null)
                yield break;

            float progress = Mathf.Clamp01(elapsed / duration);
            float pulse = Mathf.Sin(progress * Mathf.PI);

            performer.localScale = new Vector3(
                originalScale.x * (1f - pulse * amount * 0.5f),
                originalScale.y * (1f + pulse * amount),
                originalScale.z
            );

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (performer != null)
            performer.localScale = originalScale;
    }

    void HandleClap()
    {
        if (!acceptMicrophoneInput)
            return;

        ScorePlayerHit(inputOffset);
    }

    // Controller/electronic-drum scripts should call this once
    // per press or strike, on Unity's main thread.
    public void SubmitPlayerHit(float inputLatencySeconds = 0f)
    {
        ScorePlayerHit(
            Mathf.Clamp(inputLatencySeconds, 0f, 0.5f)
        );
    }

    void ScorePlayerHit(float latencySeconds)
    {
        if (!isActiveAndEnabled || !listening)
            return;

        float hitTime =
            Time.unscaledTime - playerStart - latencySeconds;

        int closest = -1;
        float smallestDifference = float.MaxValue;
        float signedDifference = 0f;

        for (int i = 0; i < currentPattern.Length; i++)
        {
            if (matched[i])
                continue;

            float difference =
                hitTime - currentPattern[i] * secondsPerBeat;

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

        PlayerHitSubmitted?.Invoke();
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
            buttonText = "Play Again";
        else if (passed)
            buttonText = "Next Rhythm";
        else
            buttonText = "Start / Retry";

        bool previousEnabled = GUI.enabled;

        GUI.enabled =
            previousEnabled && !busy && chuck != null;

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

        GUILayout.EndVertical();
        GUILayout.EndArea();
    }

    void OnDestroy()
    {
        if (detector != null)
            detector.ClapDetected -= HandleClap;
    }
}