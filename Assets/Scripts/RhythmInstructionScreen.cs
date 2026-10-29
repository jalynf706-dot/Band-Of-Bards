using TMPro;
using UnityEngine;
using System.Collections;

public class RhythmInstructionScreen : MonoBehaviour
{
    public GameObject panel;

    IEnumerator Start()
    {
        panel.SetActive(true);

        yield return new WaitUntil(
            () => Input.GetKeyDown(KeyCode.Space)
        );

        panel.SetActive(false);
    }

}

