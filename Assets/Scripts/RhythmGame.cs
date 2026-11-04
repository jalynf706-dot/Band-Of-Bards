using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class RhythmGame : MonoBehaviour
{
    public RhythmAudio rhythmAudio;
    public TMP_Text instructionText;

    public Image[] beatLights;

    const int BEATS_PER_MEASURE = 4;
    const float BEAT_LENGTH = 1f;
    const float PASS_PERCENT = 70f;

    List<int> fullRhythm = new();

    IEnumerator Start()
    {
        while (!rhythmAudio.IsReady)
        {
            yield return null;
        }

        yield return new WaitUntil(
            () => Input.GetKeyDown(KeyCode.Space)
        );

        yield return null;

        StartCoroutine(
            GameFlow()
        );

    }

    IEnumerator GameFlow()
    {

        fullRhythm.Clear();

        //--------------------------------
        // ROUND 1
        //--------------------------------

        Debug.Log("ROUND 1");

        List<int> measure1 =
            GenerateMeasure();

        fullRhythm.AddRange(
            measure1
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Hear The Rhythm"
            )
        );

        yield return StartCoroutine(
            PlaybackPhase(
                fullRhythm
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Start Rhythm Check\nPress SPACE to enter rhythm in time"
            )
        );

        yield return StartCoroutine(
            CheckPhase(
                fullRhythm,
                false
            )
        );

        //--------------------------------
        // ROUND 2
        //--------------------------------

        Debug.Log("ROUND 2");

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Create Measure 2"
            )
        );

        yield return StartCoroutine(
            PlayerCreateMeasure(
                2
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Hear The Rhythm"
            )
        );

        yield return StartCoroutine(
            PlaybackPhase(
                fullRhythm
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Start Rhythm Check\nPress SPACE to enter rhythm in time"
            )
        );

        yield return StartCoroutine(
            CheckPhase(
                fullRhythm,
                false
            )
        );

        //--------------------------------
        // ROUND 3
        //--------------------------------

        Debug.Log("ROUND 3");

        List<int> measure3 =
            GenerateMeasure();

        fullRhythm.AddRange(
            measure3
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Hear The Rhythm"
            )
        );

        yield return StartCoroutine(
            PlaybackPhase(
                fullRhythm
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Start Rhythm Check\nPress SPACE to enter rhythm in time"
            )
        );

        yield return StartCoroutine(
            CheckPhase(
                fullRhythm,
                false
            )
        );

        //--------------------------------
        // ROUND 4
        //--------------------------------

        Debug.Log("ROUND 4");

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Create Measure 4"
            )
        );

        yield return StartCoroutine(
            PlayerCreateMeasure(
                4
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Hear The Rhythm"
            )
        );

        yield return StartCoroutine(
            PlaybackPhase(
                fullRhythm
            )
        );

        yield return StartCoroutine(
            WaitForEnter(
                "Press ENTER To Start Rhythm Check\nPress SPACE to enter rhythm in time"
            )
        );

        yield return StartCoroutine(
            CheckPhase(
                fullRhythm,
                true
            )
        );
    }

    //--------------------------------------------------
    // PLAYER CREATE
    //--------------------------------------------------

    IEnumerator PlayerCreateMeasure(
        int measureNumber
    )
    {
        SetInstruction(
            "Create Measure "
            + measureNumber
            + " by pressing SPACE in time with the beat"
        );

        ClearBoard();

        List<int> measure =
            new List<int>();

        yield return StartCoroutine(
            CountIn()
        );

        for (
            int beat = 0;
            beat < 4;
            beat++
        )
        {
            bool hit = false;

            ShowCursor(
                measure.Count +
                fullRhythm.Count
            );

            float timer = 0f;

            while (
                timer < BEAT_LENGTH
            )
            {
                if (
                    Input.GetKeyDown(
                        KeyCode.Space
                    )
                )
                {
                    hit = true;

                    rhythmAudio
                        .PlayFlute();
                }

                timer +=
                    Time.deltaTime;

                yield return null;
            }

            measure.Add(
                hit ? 1 : 0
            );

            DrawPartialRhythm(
                measure,
                fullRhythm.Count
            );
        }

        fullRhythm.AddRange(
            measure
        );

        yield return new WaitForSeconds(
            1f
        );

        ClearBoard();
    }

    //--------------------------------------------------
    // PLAYBACK
    //--------------------------------------------------

    IEnumerator PlaybackPhase(
        List<int> rhythm
    )
    {
        DrawRhythm(
            rhythm
        );

        yield return StartCoroutine(
            CountIn()
        );

        SetInstruction(
            "Listen"
        );

        for (
            int beat = 0;
            beat < rhythm.Count;
            beat++
        )
        {
            DrawRhythm(
                rhythm
            );

            ShowCursor(
                beat
            );

            if (
                rhythm[beat]
                == 1
            )
            {
                rhythmAudio
                    .PlayFlute();
            }

            yield return new WaitForSeconds(
                BEAT_LENGTH
            );
        }

        ClearBoard();
    }

    //--------------------------------------------------
    // CHECK
    //--------------------------------------------------
    IEnumerator CheckPhase(
        List<int> expected,
        bool finalRound
    )
    {
        SetInstruction(
            "Repeat Rhythm"
        );

        List<int> player =
            new List<int>();

        ClearBoard();

        yield return StartCoroutine(
            CountIn()
        );

        SetInstruction(
            "Your Turn, Use SPACE To Add Beats"
        );

        for (
            int beat = 0;
            beat < expected.Count;
            beat++
        )
        {
            ShowCursor(
                beat
            );

            bool hit = false;

            float timer = 0f;

            while (
                timer < BEAT_LENGTH
            )
            {
                if (
                    Input.GetKeyDown(
                        KeyCode.Space
                    )
                )
                {
                    hit = true;

                    rhythmAudio
                        .PlayFlute();
                }

                timer +=
                    Time.deltaTime;

                yield return null;
            }

            player.Add(
                hit ? 1 : 0
            );

            DrawPlayerInput(
                player
            );
        }

        DrawPlayerInput(
            player
        );

        yield return new WaitForSeconds(
            0.5f
        );

        int correct = 0;

        for (
            int i = 0;
            i < expected.Count;
            i++
        )
        {
            if (
                expected[i] == 1 &&
                player[i] == 1
            )
            {
                beatLights[i].color =
                    Color.green;

                correct++;
            }
            else if (
                expected[i] == 0 &&
                player[i] == 0
            )
            {
                beatLights[i].color =
                    Color.gray;

                correct++;
            }
            else
            {
                beatLights[i].color =
                    Color.red;
            }
        }

        yield return new WaitForSeconds(
            2f
        );

        if (
            finalRound
        )
        {

            float percent =
                (
                    (float)correct
                    / expected.Count
                ) * 100f;

            yield return StartCoroutine(
                FinalResult(
                    percent
                )
            );
        }

        ClearBoard();
    }

    //--------------------------------------------------
    // FINAL RESULT
    //--------------------------------------------------

    IEnumerator FinalResult(
        float percent
    )
    {
        SetInstruction(
            "Score: "
            + percent.ToString("F1")
            + "%"
        );

        yield return new WaitForSeconds(
            3f
        );

        if (
            percent >= PASS_PERCENT
        )
        {
            RhythmSaveData.SimonRhythm = new List<int>(fullRhythm);

            RhythmSaveData.FestivalBPM = 60f;

            RhythmSaveData.SimonCompleted =
                true;

            SetInstruction(
                "Score: "
                + percent.ToString("F1")
                + "%\nSUCCESS! The Flute has joined your band!\nReturning to Overworld..."
            );

            yield return new WaitForSeconds(
                2f
            );

            SceneManager.LoadScene(
                "OverWorld"
            );
        }
        else
        {
            RhythmSaveData.SimonRhythm.Clear();
            RhythmSaveData.SimonCompleted =
                false;
            SetInstruction(
                "Score: "
                + percent.ToString("F1")
                + "%\nTRY AGAIN to get the Flute"
            );

            yield return new WaitForSeconds(
                2f
            );

            SceneManager.LoadScene(
                SceneManager
                    .GetActiveScene()
                    .name
            );
        }
    }

    //--------------------------------------------------
    // VISUALS
    //--------------------------------------------------
    IEnumerator WaitForEnter(
    string message
)
    {
        SetInstruction(message);

        yield return new WaitUntil(
            () => Input.GetKeyDown(
                KeyCode.Return
            )
            ||
            Input.GetKeyDown(
                KeyCode.KeypadEnter
            )
        );
    }
    void DrawRhythm(
        List<int> rhythm
    )
    {
        ClearBoard();

        for (
            int i = 0;
            i < rhythm.Count;
            i++
        )
        {
            if (
                rhythm[i] == 1
            )
            {
                beatLights[i]
                    .color =
                    Color.yellow;
            }
        }
    }

    void DrawPlayerInput(
        List<int> rhythm
    )
    {
        ClearBoard();

        for (
            int i = 0;
            i < rhythm.Count;
            i++
        )
        {
            if (
                rhythm[i] == 1
            )
            {
                beatLights[i]
                    .color =
                    Color.yellow;
            }
        }
    }

    void DrawPartialRhythm(
        List<int> rhythm,
        int offset
    )
    {
        ClearBoard();

        for (
            int i = 0;
            i < rhythm.Count;
            i++
        )
        {
            if (
                rhythm[i] == 1
            )
            {
                beatLights[
                    i + offset
                ].color =
                    Color.yellow;
            }
        }
    }

    void ShowCursor(
        int index
    )
    {
        if (
            index < 0 ||
            index >= beatLights.Length
        )
        {
            return;
        }

        beatLights[index].color =
            Color.white;
    }



    void ClearBoard()
    {
        foreach (
            Image light
            in beatLights
        )
        {
            light.color =
                Color.gray;
        }
    }

    //--------------------------------------------------
    // HELPERS
    //--------------------------------------------------

    List<int> GenerateMeasure()
    {
        List<int> measure =
            new();

        do
        {
            measure.Clear();

            for (
                int i = 0;
                i < 4;
                i++
            )
            {
                measure.Add(
                    Random.Range(
                        0,
                        2
                    )
                );
            }
        }
        while (
            !measure.Contains(
                1
            )
        );

        return measure;
    }

    IEnumerator CountIn()
    {
        SetInstruction(
            "Count In"
        );

        for (
            int i = 0;
            i < 4;
            i++
        )
        {
            rhythmAudio
                .PlayClick();

            yield return new WaitForSeconds(
                BEAT_LENGTH
            );
        }
    }

    void SetInstruction(
        string text
    )
    {

        if (
            instructionText
            != null
        )
        {
            instructionText.text =
                text;
        }
    }

    string RhythmToString(
        List<int> rhythm
    )
    {
        return "[" +
            string.Join(
                " ",
                rhythm
            ) +
            "]";
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F))
        {
            rhythmAudio.PlayFlute();
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            rhythmAudio.PlayClick();
        }
    }

}