using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    private ChallengeNPC currentChallenge;

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("Touched: " + other.gameObject.name);

        ChallengeNPC npc = other.GetComponent<ChallengeNPC>();

        if (npc != null)
        {
            currentChallenge = npc;
            Debug.Log("Found challenge NPC: " + npc.challengeName);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        ChallengeNPC npc = other.GetComponent<ChallengeNPC>();

        if (npc != null && npc == currentChallenge)
        {
            currentChallenge = null;
            Debug.Log("Left challenge NPC");
        }
    }
}