using System.Collections;
using UnityEngine;

// Música con fundido cruzado + una capa de ambiente independiente (p. ej. sonido de cueva).
public class MusicManager : MonoBehaviour
{
    [SerializeField] AudioClip startMusic;
    [SerializeField, Range(0f, 1f)] float musicVolume = 0.5f;
    [SerializeField] AudioClip startAmbient;
    [SerializeField, Range(0f, 1f)] float ambientVolume = 0.35f;
    [SerializeField] float fadeTime = 1.5f;

    static MusicManager instance;
    AudioSource[] music = new AudioSource[2];
    AudioSource ambient;
    int current;
    Coroutine musicFade, ambientFade;

    void Awake()
    {
        instance = this;
        for (int i = 0; i < 2; i++) { music[i] = NewSource(true); }
        ambient = NewSource(true);
    }

    void Start()
    {
        if (startMusic != null) { PlayMusic(startMusic, musicVolume, 0.5f); }
        if (startAmbient != null) { SetAmbient(startAmbient, ambientVolume, 0.5f); }
    }

    AudioSource NewSource(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = loop;
        s.playOnAwake = false;
        s.volume = 0f;
        return s;
    }

    public static void Play(AudioClip clip, float volume = -1f) { if (instance != null) instance.PlayMusic(clip, volume < 0 ? instance.musicVolume : volume, instance.fadeTime); }
    public static void Ambient(AudioClip clip, float volume = -1f) { if (instance != null) instance.SetAmbient(clip, volume < 0 ? instance.ambientVolume : volume, instance.fadeTime); }

    // Jingle sin bucle (victoria): apaga la música y lo toca una vez.
    public static void Jingle(AudioClip clip, float volume = 0.7f)
    {
        if (instance == null || clip == null) { return; }
        FadeOutAll(0.4f);
        var s = instance.NewSource(false);
        s.clip = clip; s.volume = volume; s.ignoreListenerPause = true;
        s.PlayDelayed(0.3f);
    }

    public static void FadeOutAll(float time)
    {
        if (instance == null) { return; }
        instance.StopAllCoroutines();
        foreach (var s in instance.music) { instance.StartCoroutine(Fade(s, 0f, time, true)); }
        instance.StartCoroutine(Fade(instance.ambient, 0f, time, true));
    }

    void PlayMusic(AudioClip clip, float volume, float time)
    {
        if (clip == null || music[current].clip == clip && music[current].isPlaying) { return; }
        var from = music[current];
        current = 1 - current;
        var to = music[current];
        if (musicFade != null) { StopCoroutine(musicFade); }
        to.clip = clip;
        to.volume = 0f;
        to.Play();
        musicFade = StartCoroutine(CrossFade(from, to, volume, time));
    }

    IEnumerator CrossFade(AudioSource from, AudioSource to, float volume, float time)
    {
        float startFrom = from.volume;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float k = t / time;
            from.volume = Mathf.Lerp(startFrom, 0f, k);
            to.volume = Mathf.Lerp(0f, volume, k);
            yield return null;
        }
        from.Stop();
        from.volume = 0f;
        to.volume = volume;
    }

    void SetAmbient(AudioClip clip, float volume, float time)
    {
        if (ambientFade != null) { StopCoroutine(ambientFade); }
        if (clip == null) { ambientFade = StartCoroutine(Fade(ambient, 0f, time, true)); return; }
        if (ambient.clip != clip) { ambient.clip = clip; ambient.volume = 0f; ambient.Play(); }
        else if (!ambient.isPlaying) { ambient.Play(); }
        ambientFade = StartCoroutine(Fade(ambient, volume, time, false));
    }

    static IEnumerator Fade(AudioSource s, float target, float time, bool stopAtEnd)
    {
        float start = s.volume;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            s.volume = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        s.volume = target;
        if (stopAtEnd && target <= 0f) { s.Stop(); }
    }
}
