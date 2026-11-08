using UnityEngine;

[RequireComponent(typeof(ChuckSubInstance))]
public class BardMicVisualizer : MonoBehaviour
{
    [Header("Drag MicCircle here")]
    public Transform targetCircle;

    [Header("Microphone settings")]
    public float sensitivity = 40f;
    public float noiseFloor = 0.005f;

    [Header("Visual settings")]
    public float maximumScaleMultiplier = 3f;
    public float smoothingSpeed = 12f;

    [Header("Live microphone reading")]
    public float microphoneLevel;

    private ChuckFloatSyncer levelSyncer;
    private Vector3 startingScale;

    void Start()
    {
        if (targetCircle == null)
        {
            Debug.LogError("Assign MicCircle to Target Circle.");
            enabled = false;
            return;
        }

        startingScale = targetCircle.localScale;

        ChuckSubInstance chuck = GetComponent<ChuckSubInstance>();

        bool started = chuck.RunCode(@"
            global float bardMicLevel;

            // Analyze the microphone without playing it through speakers.
            adc => Gain micInput => blackhole;

            while (true)
            {
                0.0 => float sumOfSquares;

                // Measure loudness over a short window of samples.
                for (0 => int i; i < 256; i++)
                {
                    micInput.last() => float sample;
                    sample * sample +=> sumOfSquares;
                    1::samp => now;
                }

                Math.sqrt(sumOfSquares / 256.0) => bardMicLevel;
            }
        ");

        if (!started)
        {
            Debug.LogError("The ChucK microphone code could not start.");
            enabled = false;
            return;
        }

        levelSyncer = gameObject.AddComponent<ChuckFloatSyncer>();
        levelSyncer.SyncFloat(chuck, "bardMicLevel");
    }

    void Update()
    {
        if (levelSyncer == null || targetCircle == null)
            return;

        microphoneLevel = (float)levelSyncer.GetCurrentValue();

        // Ignore quiet background noise and limit the response.
        float strength = Mathf.Clamp01(
            (microphoneLevel - noiseFloor) * sensitivity
        );

        float scaleMultiplier = Mathf.Lerp(
            1f, maximumScaleMultiplier, strength
        );

        Vector3 desiredScale = startingScale * scaleMultiplier;

        // Smooth the animation so the circle does not jitter.
        float blend = 1f - Mathf.Exp(-smoothingSpeed * Time.deltaTime);

        targetCircle.localScale = Vector3.Lerp(
            targetCircle.localScale,
            desiredScale,
            blend
        );
    }

    void OnDestroy()
    {
        if (levelSyncer != null)
            levelSyncer.StopSyncing();
    }
}