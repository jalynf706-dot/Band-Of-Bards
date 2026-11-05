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

    [Header("Victory performance")]
    public Transform bardPerformer;

    // Beat positions start at zero.
    // 0 = beat 1; 0.5 = the "and" after beat 1.
    private readonly float[][] patterns =
    {
        new float[] { 0f, 1f, 2f, 3f },
        new float[] { 0f, 1f, 3f },
        new float[] { 0f, 0.5f, 2f, 3f }
    };

    private readonly string[] rhythmHints =
    {
        "Clap on: 1, 2, 3, 4",
        "Clap on: 1, 2, rest on 3, clap on 4",
        "Clap on: 1, AND after 1, 3, 4"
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

    // BardDrummerVisual reads this to trigger recruitment movement.
    public bool IsRecruited => recruited;

    private float secondsPerBeat;
    private float tolerance;
    private float inputOffset;
    private float playerStart;

    private float[] currentPattern;
    private bool[] matched;

    private string instruction =
        "A drummer is training bards for the upcoming festival.";

    private string feedback =
        "\"Think you can match my rhythms? I will join the best bard here!\"";

    private string result = "";

    void Start()
    {
        chuck = GetComponent<ChuckSubInstance>();
        detector = GetComponent<BardClapDetector>();

        detector.ClapDetected += HandleClap;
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

        // Demonstrate the rhythm.
        instruction = "LISTEN to the drummer";
        yield return new WaitForSecondsRealtime(1f);

        float demoStart = Time.unscaledTime;

        for (int i = 0; i < currentPattern.Length; i++)
        {
            float target =
                demoStart + currentPattern[i] * secondsPerBeat;

            while (Time.unscaledTime < target)
                yield return null;

            feedback = "Drummer hit " + (i + 1);
            PlaySound(150);
        }

        while (Time.unscaledTime < demoStart + 4f * secondsPerBeat)
            yield return null;

        // Four count-in clicks before the player's turn.
        instruction = "GET READY - four count-in clicks";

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

        // Keep audio playback silent during the player's turn.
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

            instruction = "YOUR TURN - beat " + beat;
            yield return null;
        }

        listening = false;

        // Calculate the round score.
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
            RhythmSaveData.DrumRhythm =new List<float>(currentPattern);
            
            RhythmSaveData.FestivalBPM = beatsPerMinute;

            RhythmSaveData.DrumCompleted = true;

            instruction = "AUDITION PASSED - the bard plays a finale!";
            feedback = "Listen to your victory drum solo.";

            yield return StartCoroutine(PlayDrumFinisher());

            recruited = true;

            instruction = "DRUMMER RECRUITED!";
            feedback =
                "\"Now THAT was a performance. I'm joining your band!\"";
            SceneManager.LoadScene("OverWorld");
        }
        else if (passed)
        {
            instruction = "Round passed!";
            feedback = "\"Nice! Try this next rhythm.\"";
        }
        else
        {
            RhythmSaveData.DrumCompleted = false;
            instruction = "Try this rhythm again";
            feedback =
                "\"Listen for the spaces between the hits.\"";
        }

        busy = false;
    }

    void HandleClap()
    {
        if (!listening)
            return;

        // Score the clap without playing a delayed response sound.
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

    // Shared ChucK instrument for demonstrations and the finisher.
    string HandDrumCode()
    {
        return @"
            fun void tavernHit(float pitch, float strength)
            {
                SinOsc low => Gain mix => dac;
                SinOsc middle => mix;
                SinOsc high => mix;
                Noise hand => LPF soften => mix;

                // Different resonances create a fuller drum body.
                pitch => low.freq;
                pitch * 1.59 => middle.freq;
                pitch * 2.14 => high.freq;

                1400 => soften.freq;
                0.65 => mix.gain;

                // Initialize all voices silently.
                0 => low.gain;
                0 => middle.gain;
                0 => high.gain;
                0 => hand.gain;

                // Brief attack followed by separate decays.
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

                    // Short palm/finger contact sound.
                    0.18 * level * Math.exp(-t / 0.008)
                        => hand.gain;

                    1::ms => now;
                }

                // Fade the remaining tail to silence.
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
            // Warm center hit for the demonstration.
            started = chuck.RunCode(
                HandDrumCode() + @"
                    tavernHit(135.0, 0.9);
                "
            );
        }
        else
        {
            // Distinct higher tone for the count-in.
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
                // Two bars with offbeats, rolls, and a final accent.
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

                    // Higher, lighter stroke.
                    195.0 => float pitch;
                    0.60 => float strength;

                    // Lower center accents.
                    if (i % 3 == 0)
                    {
                        125.0 => pitch;
                        1.0 => strength;
                    }

                    // Final deep hit.
                    if (i == beats.size() - 1)
                    {
                        105.0 => pitch;
                        1.15 => strength;
                    }

                    spork ~ tavernHit(pitch, strength);
                }

                // Let the last hit finish ringing.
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

        // The phrase lasts about 3.5 seconds.
        // Leave a short pause before recruitment.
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

    // Wider panel, centered at the top.
    // Height automatically fits the text.
    float width = Mathf.Min(960f, Screen.width - 20f);
    float left = (Screen.width - width) / 2f;

    GUILayout.BeginArea(
        new Rect(left, 10f, width, Screen.height - 20f)
    );

    // Darken the panel without changing its transparency.
    Color previousBackground = GUI.backgroundColor;

    GUI.backgroundColor = new Color(0.45f, 0.45f, 0.45f, 1f);
    GUILayout.BeginVertical(panel);

    GUI.backgroundColor = previousBackground;

    // Title, round number, and button share one row.
    GUILayout.BeginHorizontal();

    GUILayout.Label("THE BARD'S AUDITION", title);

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
    GUI.enabled = previousEnabled && !busy && chuck != null;

    if (GUILayout.Button(
        buttonText,
        button,
        GUILayout.Width(170f),
        GUILayout.Height(32f)))
    {
        if (recruited)
        {
            round = 0;
            recruited = false;
        }
        else if (passed)
        {
            round++;
        }

        StartCoroutine(RunRound());
    }

    GUI.enabled = previousEnabled;

    GUILayout.EndHorizontal();

    GUILayout.Space(4);

    GUILayout.Label(instruction, label);

    if (!string.IsNullOrEmpty(feedback))
        GUILayout.Label(feedback, label);

    if (!recruited && !(busy && passed))
        GUILayout.Label(rhythmHints[round], label);

    if (!string.IsNullOrEmpty(result))
    {
        // Put the score and hit counts on one line.
        GUILayout.Label(result.Replace("\n", "    |    "), label);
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