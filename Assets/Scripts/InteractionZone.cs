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
        Debug.Log("Triggered by object: " + gameObject.name);
        if (!other.CompareTag("Player"))
            return;

        Debug.Log("Before SetCurrentNPC");

        player.SetCurrentNPC(npc);

        Debug.Log("After SetCurrentNPC");

        Debug.Log("Prompt Canvas = " + npc.promptCanvas);

        if (npc.promptCanvas != null)
        {
            npc.promptCanvas.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        player.ClearCurrentNPC();

        if (npc.promptCanvas != null)
        {
            npc.promptCanvas.SetActive(false);
        }

        if (dialogueManager != null)
        {
            dialogueManager.CloseDialogue();
        }
    }
}