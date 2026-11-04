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

    public bool IsLoadingScene { get; private set; }

    private void Start()
    {
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }

    public void StartDialogue(
        string dialogue,
        string instructions,
        string targetScene)
    {
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(true);
        }

        if (dialogueText != null)
        {
            dialogueText.text =
                dialogue +
                "\n\n" +
                instructions;
        }

        sceneName = targetScene;
        dialogueActive = true;
    }

    public void CloseDialogue()
    {
        if (IsLoadingScene)
            return;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        if (dialogueText != null)
        {
            dialogueText.text = "";
        }

        dialogueActive = false;
    }

    private void Update()
    {
        if (!dialogueActive)
            return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            IsLoadingScene = true;

            SceneManager.LoadScene(sceneName);
        }
    }
}