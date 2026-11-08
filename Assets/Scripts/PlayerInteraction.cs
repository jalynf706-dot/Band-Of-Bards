using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    private ChallengeNPC currentChallenge;

    [SerializeField]
    private DialogueManager dialogueManager;

    public void SetCurrentNPC(ChallengeNPC npc)
    {
        currentChallenge = npc;
    }

    public void ClearCurrentNPC()
    {
        currentChallenge = null;
    }

    private void Update()
    {
        if (currentChallenge == null)
            return;

        bool interactPressed = false;

        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            interactPressed = true;
        }

        if (Gamepad.current != null &&
            Gamepad.current.buttonWest.wasPressedThisFrame)
        {
            interactPressed = true;
        }

        if (interactPressed)
        {
            Debug.Log("Dialogue Manager = " + dialogueManager);

            dialogueManager.StartDialogue(
                currentChallenge.dialogue,
                currentChallenge.instructions,
                currentChallenge.sceneToLoad
            );

            if (currentChallenge.promptCanvas != null)
            {
                currentChallenge.promptCanvas.SetActive(false);
            }
        }
    }
}