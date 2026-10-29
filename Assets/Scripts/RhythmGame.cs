using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RhythmGame : MonoBehaviour
{
    public RhythmAudio rhythmAudio;
    public TMP_Text instructionText;
    public TMP_Text arrowText;

    public Image[] beatLights;

    const int BEATS_PER_MEASURE = 4;
    const float BEAT_LENGTH = 1f;

    List<int> fullRhythm = new();
    List<int> playerAnswer = new();

    IEnumerator Start()
    {
        while (!rhythmAudio.IsReady)
        {
            yield return null;
        }

        yield return new WaitUntil(
            () => Input.GetKeyDown(KeyCode.Space)
        );

        yield return StartCoroutine(GameFlow());
    }

    IEnumerator GameFlow()
    {
        fullRhythm.Clear();

        //-------------------------------
        // Measure 1 Computer
        //-------------------------------

        SetInstruction("Listen");

        List<int> measure1 = GenerateMeasure();

        fullRhythm.AddRange(measure1);

        SetInstruction(
            "Listen"
        );

        yield return StartCoroutine(
            Playback(fullRhythm)
        );

        //-------------------------------
        // Measure 2 Player
        //-------------------------------

        SetInstruction("Create Measure 2, 4 beats");

        List<int> measure2 = new();


        yield return StartCoroutine(
            RecordMeasure(measure2)
        );

        fullRhythm.AddRange(measure2);

        SetInstruction("Listen");

        yield return StartCoroutine(
            Playback(fullRhythm)
        );

        //-------------------------------
        // Measure 3 Computer
        //-------------------------------

        List<int> measure3 = GenerateMeasure();

        fullRhythm.AddRange(measure3);

        SetInstruction("Listen");

        yield return StartCoroutine(
            Playback(fullRhythm)
        );

        //-------------------------------
        // Measure 4 Player
        //-------------------------------

        SetInstruction("Create measure 4, 4 beats");

        List<int> measure4 = new();

        yield return StartCoroutine(
            RecordMeasure(measure4)
        );

        fullRhythm.AddRange(measure4);

        SetInstruction("Listen");

        yield return StartCoroutine(
            Playback(fullRhythm)
        );

        //-------------------------------
        // Final Memory Test
        //-------------------------------

        SetInstruction(
            "Repeat The Full Rhythm"
        );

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

        DrawRhythm();

        for (int i = 0; i < rhythm.Count; i++)
        {
            MoveArrow(i);

            if (rhythm[i] == 1)
            {
                rhythmAudio.PlayClick();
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

            MoveArrow(visualIndex);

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

            measure.Add(
                hit ? 1 : 0
            );

            if (hit)
            {
                beatLights[
                    visualIndex
                ].color =
                    Color.cyan;
            }
        }
    }

    IEnumerator RecordFinalAnswer()
    {
        playerAnswer.Clear();

        yield return StartCoroutine(
            CountIn()
        );

        for (
            int beat = 0;
            beat < fullRhythm.Count;
            beat++
        )
        {
            MoveArrow(beat);

            beatLights[beat].color =
                Color.yellow;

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

            playerAnswer.Add(
                hit ? 1 : 0
            );
        }
    }

    IEnumerator CountIn()
    {
        SetInstruction("Count In");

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
        foreach (Image light in beatLights)
        {
            if (light != null)
            {
                light.color =
                    Color.gray;
            }
        }
    }

    void DrawRhythm()
    {
        ResetLights();

        for (
            int i = 0;
            i < fullRhythm.Count;
            i++
        )
        {
            if (fullRhythm[i] == 1)
            {
                beatLights[i].color =
                    Color.green;
            }
        }
    }

    void MoveArrow(int beatIndex)
    {
        if (
            arrowText == null ||
            beatIndex >= beatLights.Length
        )
        {
            return;
        }

        RectTransform arrow =
            arrowText.GetComponent
            <RectTransform>();

        RectTransform beat =
            beatLights[beatIndex]
            .GetComponent
            <RectTransform>();

        arrow.position =
            beat.position +
            new Vector3(
                0,
                60,
                0
            );
    }

    void SetInstruction(
        string message
    )
    {
        if (
            instructionText != null
        )
        {
            instructionText.text =
                message;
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

                beatLights[i].color =
                    Color.red;
            }
        }

        arrowText.gameObject
            .SetActive(false);

        if (correct)
        {
            SetInstruction(
                "SUCCESS!"
            );
        }
        else
        {
            SetInstruction(
                "TRY AGAIN"
            );
        }
    }
}