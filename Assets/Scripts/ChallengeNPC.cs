using UnityEngine;

public class ChallengeNPC : MonoBehaviour
{
    public string challengeName;
    [TextArea]
    public string dialogue;
    [TextArea]
    public string instructions;

    public string sceneToLoad;
}