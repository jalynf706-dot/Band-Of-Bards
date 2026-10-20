using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class DialogueManager : MonoBehaviour
{
    public GameObject dialoguePanel;
    public TMP_Text dialogueText;

    private string sceneName;

    public void StartDialogue(
        string dialogue,
        string instructions,
        string sceneToLoad)
    {
        dialoguePanel.SetActive(true);

        dialogueText.text =
            dialogue +
            "\n\n" +
            instructions +
            "\n\nPress ENTER to begin.";

        sceneName = sceneToLoad;
    }

    void Update()
    {
        if (dialoguePanel.activeSelf &&
            Input.GetKeyDown(KeyCode.Return))
        {
            SceneManager.LoadScene(sceneName);
        }
    }
}