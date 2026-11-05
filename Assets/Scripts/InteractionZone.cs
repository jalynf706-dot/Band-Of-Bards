using UnityEngine;

public class InteractionZone : MonoBehaviour
{
    [SerializeField]
    private ChallengeNPC npc;

    [SerializeField]
    private DialogueManager dialogueManager;

    private PlayerInteraction player;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerInteraction>();

        if (npc != null &&
            npc.promptCanvas != null)
        {
            npc.promptCanvas.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (player != null)
        {
            player.SetCurrentNPC(npc);
        }

        if (npc != null &&
            npc.promptCanvas != null)
        {
            npc.promptCanvas.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (dialogueManager != null &&
            dialogueManager.IsLoadingScene)
        {
            return;
        }

        if (player != null)
        {
            player.ClearCurrentNPC();
        }

        if (npc != null &&
            npc.promptCanvas != null)
        {
            npc.promptCanvas.SetActive(false);
        }

        if (dialogueManager != null)
        {
            dialogueManager.CloseDialogue();
        }
    }
}