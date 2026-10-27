using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class CatSingingChallenge : MonoBehaviour
{
    [Header("Drag scene objects here")]
    public Transform player;
    public PlayerMovement playerMovement;
    public Transform otherRestSpot;
    public Animator catAnimator;
    public SpriteRenderer catRenderer;

    [Header("Interaction")]
    public float interactionDistance = 1.5f;
    public float runSpeed = 2f;
    public bool artworkFacesRight = true;

    [Header("Singing settings")]
    public float listeningSeconds = 5f;
    public float requiredGoodSeconds = 1f;
    public float toleranceCents = 70f;
    public float minimumVolume = 0.005f;

    [Header("Optional real purr recording")]
    public AudioClip purrRecording;
    [Header("Run-away sound")]
    public AudioClip hissRecording;

    [Header("Live readings - view while testing")]
    public string microphoneDevice;
    public float microphoneVolume;
    public float detectedPitchHz;
    public float distanceFromG;

    private enum Phase
    {
        Idle, Dialogue, Reference, Listening, Result, Running
    }

    private Phase phase;
    private AudioSource speaker;
    private AudioClip microphoneClip;
    private AudioClip referenceClip;
    private AudioClip generatedPurr;

    private Vector3 home;
    private Vector3 destination;
    private bool atOtherSpot;
    private bool movementWasEnabled;
    private bool movementLocked;

    private float phaseEnds;
    private float nextAnalysis;
    private float goodSeconds;
    private float microphoneStarted;
    private int previousPosition = -1;
    private string message = "";

    private const int Window = 2048;
    private readonly float[] samples = new float[Window];
    private readonly float[] differences = new float[600];
    private float[] interleaved;

    private bool Nearby()
    {
        return player != null &&
            Vector2.Distance(player.position, transform.position)
            <= interactionDistance;
    }

    private void Start()
    {
        if (player == null || playerMovement == null ||
            otherRestSpot == null || catAnimator == null ||
            catRenderer == null)
        {
            Debug.LogError(
                "Assign all five references on CatSingingChallenge.",
                this);
            enabled = false;
            return;
        }

        home = transform.position;
        catAnimator.SetBool("IsRunning", false);

        speaker = GetComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.loop = false;
        speaker.spatialBlend = 0f;
        speaker.volume = 0.5f;

        referenceClip = MakeSound(false);
        generatedPurr = MakeSound(true);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (phase == Phase.Idle)
        {
            if (Nearby() && keyboard != null &&
                keyboard.eKey.wasPressedThisFrame)
            {
                movementWasEnabled = playerMovement.enabled;
                playerMovement.enabled = false;
                movementLocked = true;
                phase = Phase.Dialogue;
            }
        }
        else if (phase == Phase.Reference)
        {
            if (Time.time >= phaseEnds)
            {
                phase = Phase.Listening;
                phaseEnds = Time.time + listeningSeconds;
                nextAnalysis = Time.time;
            }
        }
        else if (phase == Phase.Listening)
        {
            if (Time.time >= nextAnalysis)
            {
                nextAnalysis = Time.time + 0.05f;
                AnalyzeMicrophone();

                if (detectedPitchHz > 0f &&
                    distanceFromG <= toleranceCents)
                {
                    goodSeconds += 0.05f;
                }
            }

            if (goodSeconds >= requiredGoodSeconds)
                FinishAttempt(true);
            else if (Time.time >= phaseEnds)
                FinishAttempt(false);
        }
        else if (phase == Phase.Running)
        {
            transform.position = Vector3.MoveTowards(
                transform.position, destination,
                runSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, destination) < 0.01f)
            {
                transform.position = destination;
                atOtherSpot = !atOtherSpot;
                catAnimator.SetBool("IsRunning", false);
                phase = Phase.Idle;
            }
        }

        if (keyboard != null &&
            keyboard.escapeKey.wasPressedThisFrame &&
            phase != Phase.Idle && phase != Phase.Running)
        {
            CloseInteraction();
        }
    }

    private void BeginAttempt()
    {
        string[] devices = Microphone.devices;

        if (devices.Length == 0)
        {
            message = "No microphone found. Check your Mac microphone settings.";
            phase = Phase.Result;
            return;
        }

        microphoneDevice = devices[0];

        // Prefer the MacBook's built-in microphone.
        foreach (string device in devices)
        {
            string lower = device.ToLowerInvariant();
            if (lower.Contains("macbook") || lower.Contains("built-in"))
            {
                microphoneDevice = device;
                break;
            }
        }

        Microphone.GetDeviceCaps(microphoneDevice, out int min, out int max);
        int rate = 24000;
        if (max > 0)
            rate = Mathf.Clamp(rate, Mathf.Max(1, min), max);

        microphoneClip = Microphone.Start(
            microphoneDevice, true, 2, rate);

        if (microphoneClip == null)
        {
            message = "The microphone could not start. Check Unity's permission.";
            phase = Phase.Result;
            return;
        }

        interleaved = new float[Window * microphoneClip.channels];
        microphoneStarted = Time.time;
        previousPosition = -1;
        goodSeconds = 0f;
        detectedPitchHz = 0f;
        distanceFromG = 999f;

        speaker.clip = referenceClip;
        speaker.Play();

        phase = Phase.Reference;

        // Two-second reference, followed by a quiet gap.
        phaseEnds = Time.time + 2.6f;
    }

    private void AnalyzeMicrophone()
    {
        detectedPitchHz = 0f;
        distanceFromG = 999f;

        if (microphoneClip == null ||
            !Microphone.IsRecording(microphoneDevice))
            return;

        if (Time.time - microphoneStarted <
            (float)Window / microphoneClip.frequency)
            return;

        int position = Microphone.GetPosition(microphoneDevice);
        if (position == previousPosition)
            return;

        previousPosition = position;
        int start = (position - Window + microphoneClip.samples)
                    % microphoneClip.samples;

        if (!microphoneClip.GetData(interleaved, start))
            return;

        int channels = microphoneClip.channels;
        float mean = 0f;

        for (int i = 0; i < Window; i++)
        {
            float value = 0f;
            for (int c = 0; c < channels; c++)
                value += interleaved[i * channels + c];

            samples[i] = value / channels;
            mean += samples[i];
        }

        mean /= Window;
        float energy = 0f;

        for (int i = 0; i < Window; i++)
        {
            samples[i] -= mean;
            energy += samples[i] * samples[i];
        }

        microphoneVolume = Mathf.Sqrt(energy / Window);
        if (microphoneVolume < minimumVolume)
            return;

        // YIN-style pitch estimate, approximately 65–1000 Hz.
        int rate = microphoneClip.frequency;
        int minLag = Mathf.Max(2, rate / 1000);
        int maxLag = Mathf.Min(rate / 65, differences.Length - 2);
        maxLag = Mathf.Min(maxLag, Window / 2 - 1);

        float cumulative = 0f;
        differences[0] = 1f;

        for (int lag = 1; lag <= maxLag; lag++)
        {
            float sum = 0f;
            for (int i = 0; i < Window / 2; i++)
            {
                float delta = samples[i] - samples[i + lag];
                sum += delta * delta;
            }

            cumulative += sum;
            differences[lag] = cumulative > 0f
                ? sum * lag / cumulative : 1f;
        }

        for (int lag = minLag; lag < maxLag; lag++)
        {
            if (differences[lag] >= 0.18f)
                continue;

            while (lag + 1 < maxLag &&
                   differences[lag + 1] < differences[lag])
                lag++;

            float left = differences[lag - 1];
            float center = differences[lag];
            float right = differences[lag + 1];
            float denominator = left - 2f * center + right;

            float correction = Mathf.Abs(denominator) > 0.000001f
                ? 0.5f * (left - right) / denominator : 0f;

            float period = lag + Mathf.Clamp(correction, -0.5f, 0.5f);
            detectedPitchHz = rate / period;

            // G3 = approximately 196 Hz. Accept G in other octaves too.
            float cents = 1200f * Mathf.Log(detectedPitchHz / 196f, 2f);
            distanceFromG = Mathf.Abs(
                Mathf.Repeat(cents + 600f, 1200f) - 600f);
            return;
        }
    }

    private void FinishAttempt(bool success)
{
    StopMicrophone();

    if (success)
    {
        speaker.clip = purrRecording != null
            ? purrRecording : generatedPurr;
        speaker.Play();

        message = "Purrr... The cat approves of your performance!";
        phase = Phase.Result;
    }
    else
    {
        // Hiss as the cat starts running away.
        speaker.Stop();

        if (hissRecording != null)
        {
            speaker.clip = hissRecording;
            speaker.Play();
        }

        UnlockPlayer();

        destination = atOtherSpot
            ? home : otherRestSpot.position;

        destination.z = transform.position.z;

        float direction =
            destination.x - transform.position.x;

        if (Mathf.Abs(direction) > 0.01f)
        {
            catRenderer.flipX = artworkFacesRight
                ? direction < 0f : direction > 0f;
        }

        catAnimator.SetBool("IsRunning", true);
        phase = Phase.Running;
    }
}

    private void StopMicrophone()
    {
        if (microphoneClip == null) return;
        Microphone.End(microphoneDevice);
        Destroy(microphoneClip);
        microphoneClip = null;
    }

    private void UnlockPlayer()
    {
        if (!movementLocked) return;
        if (playerMovement != null)
            playerMovement.enabled = movementWasEnabled;
        movementLocked = false;
    }

    private void CloseInteraction()
    {
        StopMicrophone();
        if (speaker != null) speaker.Stop();
        UnlockPlayer();
        phase = Phase.Idle;
    }

    private AudioClip MakeSound(bool purr)
    {
        const int rate = 24000;
        float[] data = new float[rate * 2];
        float noise = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float envelope = Mathf.Clamp01(t / 0.04f) *
                Mathf.Clamp01((2f - t) / 0.15f);

            if (purr)
            {
                noise = 0.92f * noise +
                    0.08f * Random.Range(-1f, 1f);
                float pulse = 0.5f + 0.5f *
                    Mathf.Sin(2f * Mathf.PI * 26f * t);

                data[i] = envelope * pulse *
                    (0.3f * Mathf.Sin(2f * Mathf.PI * 85f * t)
                     + 0.4f * noise);
            }
            else
            {
                data[i] = envelope * 0.35f *
                    Mathf.Sin(2f * Mathf.PI * 196f * t);
            }
        }

        AudioClip clip = AudioClip.Create(
            purr ? "Generated Purr" : "Reference G",
            data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void OnGUI()
    {
        if (!enabled) return;

        if (phase == Phase.Idle)
        {
            if (Nearby())
                GUI.Box(new Rect(Screen.width / 2f - 140f,
                    Screen.height - 65f, 280f, 40f),
                    "Press E to interact with the cat");
            return;
        }

        if (phase == Phase.Running) return;

        float width = Mathf.Min(500f, Screen.width - 20f);
        GUILayout.BeginArea(new Rect(
            (Screen.width - width) / 2f,
            Screen.height - 230f, width, 220f), GUI.skin.box);

        GUILayout.Label("TAVERN CAT");
        GUILayout.Space(10);

        if (phase == Phase.Dialogue)
        {
            GUILayout.Label("The cat looks up expectantly.");
            GUILayout.Label("Sing the note G to win its affection?");
            GUILayout.Space(10);

            if (GUILayout.Button("Sing", GUILayout.Height(35)))
                BeginAttempt();

            if (GUILayout.Button("Leave", GUILayout.Height(35)))
                CloseInteraction();
        }
        else if (phase == Phase.Reference)
        {
            GUILayout.Label("Listen to G... wait until it is your turn.");
        }
        else if (phase == Phase.Listening)
        {
            GUILayout.Label("Your turn! Sing or hum G.");
            GUILayout.Label("Time left: " +
                Mathf.Max(0f, phaseEnds - Time.time).ToString("0.0"));

            GUILayout.HorizontalSlider(
                goodSeconds / Mathf.Max(0.1f, requiredGoodSeconds),
                0f, 1f);

            GUILayout.Label(detectedPitchHz <= 0f
                ? "Waiting for a clear, steady note..."
                : distanceFromG <= toleranceCents
                    ? "That's it! Keep singing."
                    : "Try matching the note a little more closely.");
        }
        else if (phase == Phase.Result)
        {
            GUILayout.Label(message);
            if (GUILayout.Button("Close", GUILayout.Height(35)))
                CloseInteraction();
        }

        GUILayout.EndArea();
    }

    private void OnDisable()
    {
        CloseInteraction();
        if (catAnimator != null)
            catAnimator.SetBool("IsRunning", false);
    }

    private void OnDestroy()
    {
        if (referenceClip != null) Destroy(referenceClip);
        if (generatedPurr != null) Destroy(generatedPurr);
    }
}