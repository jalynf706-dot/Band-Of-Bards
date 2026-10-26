using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RhythmGame : MonoBehaviour
{
    public List<int> playerRhythm = new List<int>();

    bool acceptingInput = false;

    bool playerPressedThisBeat = false;

    public RhythmAudio rhythmAudio;

    List<int> rhythm = new();

    void Start()
    {
        GenerateRhythm();

        StartCoroutine(PlayRhythm());
    }
    void Update()
    {
        if (acceptingInput && Input.GetKeyDown(KeyCode.Space))
        {
            playerPressedThisBeat = true;

            rhythmAudio.PlayClick();

            Debug.Log("Pressed");

            if (playerRhythm.Count >= rhythm.Count)
            {
                acceptingInput = false;

                Debug.Log("Input Complete");

                CheckAnswer();
            }
        }
    }
    void CheckAnswer()
    {
        bool correct = true;

        for (int i = 0; i < rhythm.Count; i++)
        {
            if (playerRhythm[i] != rhythm[i])
            {
                correct = false;
                break;
            }
        }

        if (correct)
        {
            Debug.Log("CORRECT!");
        }
        else
        {
            Debug.Log("WRONG!");
        }
    }


    void GenerateRhythm()
    {
        rhythm.Clear();

        for (int i = 0; i < 4; i++)
        {
            rhythm.Add(Random.Range(0, 2));
        }

        Debug.Log(string.Join(",", rhythm));
    }

    IEnumerator PlayRhythm()
    {
        Debug.Log("PLAYING RHYTHM");

        yield return StartCoroutine(CountIn());

        foreach (int beat in rhythm)
        {
            Debug.Log("Current beat = " + beat);

            if (beat == 1)
            {
                Debug.Log("PLAYING NOTE");
                rhythmAudio.PlayClick();
            }

            yield return new WaitForSeconds(1);
        }
        Debug.Log("Get Ready");

        //yield return StartCoroutine(CountIn());

        acceptingInput = true;

        Debug.Log("YOUR TURN");

        StartCoroutine(RecordPlayerRhythm());
    }
    IEnumerator CountIn()
    {
        for (int i = 0; i < 4; i++)
        {
            rhythmAudio.PlayClick();

            Debug.Log("Count In: " + (i + 1));

            yield return new WaitForSeconds(1);
        }
    }

    IEnumerator RecordPlayerRhythm()
    {
        playerRhythm.Clear();

        for (int i = 0; i < rhythm.Count; i++)
        {
            playerPressedThisBeat = false;

            yield return new WaitForSeconds(1);

            if (playerPressedThisBeat)
            {
                playerRhythm.Add(1);
            }
            else
            {
                playerRhythm.Add(0);
            }

            Debug.Log("Recorded Beat: " + playerRhythm[i]);
        }

        acceptingInput = false;

        CheckAnswer();
    }
}