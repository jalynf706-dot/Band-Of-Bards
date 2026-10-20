using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    private ChallengeNPC currentChallenge;

    public DialogueManager dialogueManager;

    private bool activated = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        ChallengeNPC npc =
            other.GetComponent<ChallengeNPC>();

        if (npc != null && !activated)
        {
            currentChallenge = npc;

            dialogueManager.StartDialogue(
                npc.dialogue,
                npc.instructions,
                npc.sceneToLoad
            );

            activated = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        ChallengeNPC npc =
            other.GetComponent<ChallengeNPC>();

        if (npc == currentChallenge)
        {
            currentChallenge = null;
            activated = false;
        }
    }
}