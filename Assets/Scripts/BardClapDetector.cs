using UnityEngine;

[RequireComponent(typeof(ChuckSubInstance))]
public class BardClapDetector : MonoBehaviour
{
    public SpriteRenderer circleRenderer;

    [Header("Clap detection")]
    public float hitThreshold = 0.025f;
    public float resetThreshold = 0.01f;
    public float cooldownSeconds = 0.20f;

    [Header("Live results")]
    public int hitCount;
    public event System.Action ClapDetected;

    private ChuckSubInstance chuck;
    private ChuckEventListener hitListener;
    private Color originalColor;
    private float flashUntil;
    private bool running;

    void Start()
    {
        if (circleRenderer == null)
        {
            Debug.LogError("Assign MicCircle to Circle Renderer.");
            enabled = false;
            return;
        }

        originalColor = circleRenderer.color;
        chuck = GetComponent<ChuckSubInstance>();

        bool started = chuck.RunCode(@"
            global Event bardClap;
            global float bardHitThreshold;
            global float bardResetThreshold;
            global float bardCooldown;

            adc => Gain clapInput => blackhole;

            // Allow Unity to send the starting settings.
            250::ms => now;

            0 => int armed;
            now => time nextAllowed;
            0::samp => dur quietTime;

            while (true)
            {
                0.0 => float sum;

                for (0 => int i; i < 256; i++)
                {
                    clapInput.last() => float sample;
                    sample * sample +=> sum;
                    1::samp => now;
                }

                Math.sqrt(sum / 256.0) => float level;

                // Require a short quiet gap before another hit.
                if (level < bardResetThreshold)
                {
                    256::samp +=> quietTime;

                    if (quietTime >= 40::ms && now >= nextAllowed)
                        1 => armed;
                }
                else
                {
                    0::samp => quietTime;
                }

                if (armed && level >= bardHitThreshold
                    && now >= nextAllowed)
                {
                    bardClap.broadcast();
                    0 => armed;
                    0::samp => quietTime;
                    now + bardCooldown::second => nextAllowed;
                }
            }
        ");

        if (!started)
        {
            Debug.LogError("ChucK could not start clap detection.");
            enabled = false;
            return;
        }

        running = true;
        SendSettings();

        hitListener = gameObject.AddComponent<ChuckEventListener>();
        hitListener.ListenForEvent(chuck, "bardClap", OnClap);
    }

    void SendSettings()
    {
        float threshold = Mathf.Max(0.0001f, hitThreshold);

        chuck.SetFloat("bardHitThreshold", threshold);
        chuck.SetFloat(
            "bardResetThreshold",
            Mathf.Clamp(resetThreshold, 0.00001f, threshold * 0.9f)
        );
        chuck.SetFloat(
            "bardCooldown",
            Mathf.Max(0.05f, cooldownSeconds)
        );
    }

    void Update()
    {
        if (!running)
            return;

        // Keep Inspector sensitivity adjustments working.
        SendSettings();
    }

    void OnClap()
    {
        if (!isActiveAndEnabled)
            return;

        BardAudition audition = GetComponent<BardAudition>();

        // Ignore detections during demonstrations and count-ins.
        if (audition == null || !audition.IsPlayerTurn)
            return;

        hitCount++;
        flashUntil = Time.unscaledTime + 0.12f;

        Debug.Log("Drum hit! Total: " + hitCount);

        ClapDetected?.Invoke();
    }
}