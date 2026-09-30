using UnityEngine;

public class ChunityTest : MonoBehaviour
{
    public ChuckMainInstance chuck;

    void Start()
    {
        chuck.RunCode(@"
            <<< ""Hello from Chunity!"" >>>;
        ");
    }
}