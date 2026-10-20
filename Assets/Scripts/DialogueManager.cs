using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public GameObject dialoguePanel;
    public TMP_Text dialogueText;

    private string sceneName;
    private bool dialogueActive;

    private void Start()
    {
        dialoguePanel.SetActive(false);
    }

    public void StartDialogue(
        string dialogue,
        string instructions,
        string targetScene)
    {
        dialoguePanel.SetActive(true);

        dialogueText.text =
            dialogue +
            "\n\n" +
            instructions +
            "\n\nPress SPACE to begin.";

        sceneName = targetScene;
        dialogueActive = true;
    }

    public void CloseDialogue()
    {
        dialoguePanel.SetActive(false);
        dialogueText.text = "";
        dialogueActive = false;
    }

    private void Update()
    {
        if (!dialogueActive)
            return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(sceneName);
        }
    }
}