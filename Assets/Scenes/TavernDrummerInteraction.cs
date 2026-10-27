using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TavernDrummerInteraction : MonoBehaviour
{
    [Header("Drag scene objects here")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 2f;
    [SerializeField] private string challengeScene = "DrumAudition";
    [SerializeField] private string drummerName = "Bram";

    [Header("Dialogue")]
    [TextArea(2, 5)]
    [SerializeField] private string[] dialogueLines =
    {
        "Looking for a drummer for the festival? I might be interested.",
        "First, let me hear your rhythm. Listen to my pattern, then clap it back.",
        "Ready to audition? Let's hear what you've got!"
    };

    private bool talking;
    private bool loading;
    private bool restoreMovement;
    private int lineIndex;
    private string errorMessage = "";

    private bool PlayerIsNearby()
    {
        return player != null &&
            Vector2.Distance(player.position, transform.position)
            <= interactionDistance;
    }

    private void Update()
    {
        if (loading || player == null)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (talking)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseDialogue();
                return;
            }

            if (keyboard.eKey.wasPressedThisFrame)
                AdvanceDialogue();

            return;
        }

        if (PlayerIsNearby() &&
            keyboard.eKey.wasPressedThisFrame)
        {
            OpenDialogue();
        }
    }

    private void OpenDialogue()
    {
        if (playerMovement == null)
        {
            Debug.LogError(
                "Assign Player Movement on TavernDrummerInteraction.",
                this
            );
            return;
        }

        talking = true;
        lineIndex = 0;
        errorMessage = "";

        restoreMovement = playerMovement.enabled;
        playerMovement.enabled = false;
    }

    private void AdvanceDialogue()
    {
        int count = dialogueLines == null ? 0 : dialogueLines.Length;

        if (lineIndex < count - 1)
        {
            lineIndex++;
            return;
        }

        StartChallenge();
    }

    private void StartChallenge()
    {
        if (!Application.CanStreamedLevelBeLoaded(challengeScene))
        {
            errorMessage =
                "Scene not available: " + challengeScene +
                ". Add it to the Build Profiles Scene List.";

            Debug.LogError(errorMessage, this);
            return;
        }

        loading = true;
        CloseDialogue();
        SceneManager.LoadScene(challengeScene);
    }

    private void CloseDialogue()
    {
        if (!talking)
            return;

        talking = false;

        if (playerMovement != null)
            playerMovement.enabled = restoreMovement;
    }

    private void OnDisable()
    {
        CloseDialogue();
    }

    private void OnGUI()
    {
        if (player == null || loading)
            return;

        float width = Mathf.Min(720f, Screen.width - 24f);
        float left = (Screen.width - width) / 2f;

        GUIStyle textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            wordWrap = true
        };

        GUIStyle promptStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 20,
            alignment = TextAnchor.MiddleCenter
        };

        if (!talking)
        {
            if (PlayerIsNearby())
            {
                GUI.Box(
                    new Rect(left, Screen.height - 80f, width, 50f),
                    "Press E to talk to " + drummerName,
                    promptStyle
                );
            }

            return;
        }

        float height = Mathf.Min(280f, Screen.height - 24f);

        GUILayout.BeginArea(
            new Rect(left, Screen.height - height - 12f, width, height),
            GUI.skin.box
        );

        GUILayout.Label(drummerName, textStyle);
        GUILayout.Space(8);

        if (dialogueLines != null &&
            dialogueLines.Length > 0 &&
            lineIndex < dialogueLines.Length)
        {
            GUILayout.Label(dialogueLines[lineIndex], textStyle);
        }
        else
        {
            GUILayout.Label("Ready to audition?", textStyle);
        }

        if (!string.IsNullOrEmpty(errorMessage))
            GUILayout.Label(errorMessage);

        GUILayout.FlexibleSpace();

        bool finalLine = dialogueLines == null ||
                         lineIndex >= dialogueLines.Length - 1;

        GUILayout.Label(
            finalLine
                ? "E: Start audition    |    Esc: Leave"
                : "E: Continue    |    Esc: Leave"
        );

        GUILayout.BeginHorizontal();

        if (GUILayout.Button(
            finalLine ? "Start Audition" : "Continue",
            GUILayout.Height(36)))
        {
            AdvanceDialogue();
        }

        if (GUILayout.Button("Maybe Later", GUILayout.Height(36)))
            CloseDialogue();

        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}