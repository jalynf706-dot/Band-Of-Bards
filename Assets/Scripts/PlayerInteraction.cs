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

        if (Keyboard.current.eKey.wasPressedThisFrame)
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