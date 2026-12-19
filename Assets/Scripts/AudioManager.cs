using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>
/// Plays sound effects from a SoundLibrary: AudioManager.Play(Sound.WordFound).
/// Both scenes contain one; the first to wake survives scene loads (DontDestroyOnLoad), so
/// a sound started just before a scene change keeps playing, and later copies remove
/// themselves. A few AudioSources are reused in turn so sounds can overlap.
/// </summary>
public partial class AudioManager : MonoBehaviour
{
    private const string MutedKey = "set.sfx"; // PlayerPrefs: a device preference, like the language

    [SerializeField] private SoundLibrary library;
    [SerializeField] private int voices = 6;

    [AutoStaticsCleanup] private static AudioManager instance;

    private AudioSource[] sources;
    private int nextSource;

    public static bool Muted
    {
        get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <param name="pitch">1 = normal; higher is faster and higher (1.06 is about a semitone).</param>
    /// <param name="delay">Seconds to wait before playing.</param>
    public static void Play(Sound sound, float pitch = 1f, float delay = 0f)
    {
        if (instance != null && !Muted) instance.PlayClip(sound, pitch, delay);
    }

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        sources = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void PlayClip(Sound sound, float pitch, float delay)
    {
        SoundLibrary.Entry entry = library != null ? library.Get(sound) : null;
        if (entry == null || entry.clips.Length == 0) return;

        AudioSource source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;
        source.clip = entry.clips[Random.Range(0, entry.clips.Length)];
        source.volume = entry.volume;
        source.pitch = pitch;
        if (delay > 0f) source.PlayDelayed(delay);
        else source.Play();
    }
}
