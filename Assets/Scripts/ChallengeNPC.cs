using UnityEngine;

public class ChallengeNPC : MonoBehaviour
{
    public string challengeName;

    [TextArea(3, 5)]
    public string dialogue;

    [TextArea(5, 10)]
    public string instructions;

    public string sceneToLoad;

    public GameObject promptCanvas;
}