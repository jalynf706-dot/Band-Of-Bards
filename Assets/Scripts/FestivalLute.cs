using UnityEngine;
using UnityEngine.InputSystem;

public class FestivalLute : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource luteSource;

    void Update()
    {
        // LIVE JAM (Placeholder Spacebar Input)
        // Can be mapped to the Xbox controller or MIDI kit later
        if (
            (Keyboard.current != null &&
             Keyboard.current.spaceKey.wasPressedThisFrame)

            ||

            (Gamepad.current != null &&
             Gamepad.current.buttonSouth.wasPressedThisFrame)
           )
        {
            PlayLiveLute();
        }
    }

    void PlayLiveLute()
    {
        if (luteSource != null)
        {
            // Randomize pitch slightly for a more organic feel
            luteSource.pitch = Random.Range(0.95f, 1.05f);
            luteSource.Play();
        }
    }
}