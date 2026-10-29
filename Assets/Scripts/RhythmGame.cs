using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RhythmGame : MonoBehaviour
{
    public RhythmAudio rhythmAudio;

    public Image[] beatLights;

    const int BEATS_PER_MEASURE = 4;
    const float BEAT_LENGTH = 1f;

    List<int> fullRhythm = new();
    List<int> playerAnswer = new();

    void Start()
    {
        Debug.Log("Beat Lights Found: " + beatLights.Length);

        StartCoroutine(GameFlow());
    }

    IEnumerator GameFlow()
    {
        fullRhythm.Clear();

        // Measure 1 - Computer

        List<int> measure1 = GenerateMeasure();
        fullRhythm.AddRange(measure1);

        yield return StartCoroutine(
            Playback(fullRhythm)
        );

        // Measure 2 - Player

        List<int> measure2 = new();

        yield return StartCoroutine(
            RecordMeasure(measure2)
        );

        fullRhythm.AddRange(measure2);

        yield return StartCoroutine(
            Playback(fullRhythm)
        );

        // Measure 3 - Computer

        List<int> measure3 = GenerateMeasure();

        fullRhythm.AddRange(measure3);

        yield return StartCoroutine(
            Playback(fullRhythm)
        );

        // Measure 4 - Player

        List<int> measure4 = new();

        yield return StartCoroutine(
            RecordMeasure(measure4)
        );

        fullRhythm.AddRange(measure4);

        yield return StartCoroutine(
            Playback(fullRhythm)
        );

        Debug.Log("FINAL MEMORY TEST");

        yield return StartCoroutine(
            RecordFinalAnswer()
        );

        CheckAnswer();
    }

    List<int> GenerateMeasure()
    {
        List<int> measure = new();

        do
        {
            measure.Clear();

            for (int i = 0; i < 4; i++)
            {
                measure.Add(
                    Random.Range(0, 2)
                );
            }

        }
        while (!measure.Contains(1));

        return measure;
    }

    IEnumerator Playback(List<int> rhythm)
    {
        yield return StartCoroutine(
            CountIn()
        );

        ResetLights();

        for (int i = 0; i < rhythm.Count; i++)
        {
            if (i >= beatLights.Length)
            {
                Debug.LogError(
                    "Missing beat light " + i
                );

                yield break;
            }

            if (beatLights[i] == null)
            {
                Debug.LogError(
                    "Beat light " + i + " is NULL"
                );

                yield break;
            }

            beatLights[i].color = Color.white;

            if (rhythm[i] == 1)
            {
                rhythmAudio.PlayClick();

                beatLights[i].color = Color.green;
            }

            yield return new WaitForSeconds(
                BEAT_LENGTH
            );
        }
    }

    IEnumerator RecordMeasure(
        List<int> measure
    )
    {
        yield return StartCoroutine(
            CountIn()
        );

        int startBeat = fullRhythm.Count;

        for (int beat = 0; beat < 4; beat++)
        {
            int visualIndex =
                startBeat + beat;

            if (visualIndex < beatLights.Length)
            {
                beatLights[visualIndex].color =
                    Color.blue;
            }

            bool hit = false;

            float timer = 0;

            while (timer < BEAT_LENGTH)
            {
                if (
                    Input.GetKeyDown(
                        KeyCode.Space
                    )
                )
                {
                    hit = true;

                    rhythmAudio.PlayClick();
                }

                timer += Time.deltaTime;

                yield return null;
            }

            measure.Add(hit ? 1 : 0);
        }
    }

    IEnumerator RecordFinalAnswer()
    {
        Debug.Log(
    "Repeat all 16 beats from memory!"
);
        playerAnswer.Clear();

        yield return StartCoroutine(
            CountIn()
        );

        ResetLights();

        for (int beat = 0; beat < fullRhythm.Count; beat++)
        {
            Debug.Log(
                "Waiting for Beat " + beat
            );

            beatLights[beat].color =
                Color.yellow;

            bool hit = false;

            float timer = 0f;

            while (timer < BEAT_LENGTH)
            {
                if (
                    Input.GetKeyDown(
                        KeyCode.Space
                    )
                )
                {
                    hit = true;

                    rhythmAudio.PlayClick();

                    Debug.Log(
                        "Player Hit Beat " + beat
                    );
                }

                timer += Time.deltaTime;

                yield return null;
            }

            playerAnswer.Add(
                hit ? 1 : 0
            );
        }

        Debug.Log(
            "Recorded Beats: "
            + string.Join(",", playerAnswer)
        );
    }

    IEnumerator CountIn()
    {
        for (int i = 0; i < 4; i++)
        {
            rhythmAudio.PlayClick();

            yield return new WaitForSeconds(
                BEAT_LENGTH
            );
        }
    }

    void ResetLights()
    {
        foreach (
            Image light
            in beatLights
        )
        {
            if (light != null)
            {
                light.color = Color.gray;
            }
        }
    }

    void CheckAnswer()
    {
        bool correct = true;

        for (
            int i = 0;
            i < fullRhythm.Count;
            i++
        )
        {
            if (
                playerAnswer[i]
                != fullRhythm[i]
            )
            {
                correct = false;
                break;
            }
        }

        if (correct)
        {
            Debug.Log("SUCCESS");
        }
        else
        {
            Debug.Log("FAIL");
        }
    }
}