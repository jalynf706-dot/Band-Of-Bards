using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class ExplorationMusic : MonoBehaviour
{
    private static ExplorationMusic instance;

    [Header("Songs")]
    public AudioClip explorationSong;
    public AudioClip festivalIntroSong;

    [Header("Volume")]
    [Range(0f, 1f)]
    public float volume = 0.15f;

    [Header("Transition")]
    [Min(0f)]
    public float fadeSeconds = 1f;

    [Header("Scene names")]
    public string festivalSceneName = "Festival";

    public string[] explorationScenes =
    {
        "OverWorld",
        "TavernInterior"
    };

    private AudioSource musicSource;
    private Coroutine transition;
    private AudioClip requestedSong;

    private void Awake()
    {
        // Keep only one music player across all scenes.
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = GetComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0f;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        if (instance == this)
            UpdateMusicForScene(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateMusicForScene(scene.name);
    }

    private void UpdateMusicForScene(string sceneName)
    {
        if (sceneName == festivalSceneName)
        {
            ChangeSong(festivalIntroSong);
            return;
        }

        foreach (string explorationScene in explorationScenes)
        {
            if (sceneName == explorationScene)
            {
                ChangeSong(explorationSong);
                return;
            }
        }

        // Fade to silence in trials and other scenes.
        ChangeSong(null);
    }

    private void ChangeSong(AudioClip nextSong)
    {
        // Keep playback uninterrupted between exploration scenes.
        if (requestedSong == nextSong)
            return;

        requestedSong = nextSong;

        if (transition != null)
            StopCoroutine(transition);

        transition = StartCoroutine(FadeToSong(nextSong));
    }

    private IEnumerator FadeToSong(AudioClip nextSong)
    {
        if (musicSource.isPlaying)
            yield return FadeVolume(0f);

        musicSource.Stop();
        musicSource.clip = nextSong;
        musicSource.volume = 0f;

        if (nextSong != null)
        {
            musicSource.Play();
            yield return FadeVolume(volume);
        }

        transition = null;
    }

    private IEnumerator FadeVolume(float targetVolume)
    {
        float startingVolume = musicSource.volume;
        float duration = Mathf.Max(0f, fadeSeconds);

        if (duration > 0f)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;

                musicSource.volume = Mathf.Lerp(
                    startingVolume,
                    targetVolume,
                    Mathf.Clamp01(elapsed / duration)
                );

                yield return null;
            }
        }

        musicSource.volume = targetVolume;
    }

    // Call this before the band performance starts.
    public static void StopBackgroundMusic()
    {
        if (instance != null)
            instance.ChangeSong(null);
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }
}