using UnityEngine;
using UnityEngine.InputSystem;

public class FestivalLute : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource luteSource;

    void Start()
    {
        if (luteSource == null)
        {
            Debug.LogError("FestivalLute: Lute Source is not assigned in the Inspector!");
        }
        else if (luteSource.clip == null && luteSource.resource == null)
        {
            Debug.LogError("FestivalLute: Audio Source has no audio file assigned in Audio Generator!");
        }
    }

    void Update()
    {
        bool keyboardHit = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        // Xbox 'A' button (buttonSouth) or Right Bumper (rightShoulder)
        bool gamepadHit = Gamepad.current != null &&
            (Gamepad.current.buttonSouth.wasPressedThisFrame ||
             Gamepad.current.rightShoulder.wasPressedThisFrame);

        if (keyboardHit || gamepadHit)
        {
            PlayLiveLute();
        }
    }

    void PlayLiveLute()
    {
        if (luteSource == null) return;

        // Randomize pitch slightly for a more organic feel
        luteSource.pitch = Random.Range(0.95f, 1.05f);

        if (luteSource.clip != null)
        {
            luteSource.PlayOneShot(luteSource.clip);
        }
        else
        {
            luteSource.Play();
        }
    }
}