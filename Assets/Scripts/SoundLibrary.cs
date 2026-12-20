using System;
using UnityEngine;

/// <summary>Game moments that play a sound. Stored as numbers in assets: only add at the end.</summary>
public enum Sound
{
    Tap,
    LetterSelect,
    LetterLand,
    WordFound,
    AlreadyFound,
    NotAWord,
    BonusWord,
    Coins,
    HintReveal,
    PickMode,
    NotEnoughCoins,
    Shuffle,
    LastWord,
    LevelComplete,
    WorldComplete,    // played together with WorldCompleteHit
    WorldCompleteHit,
    WheelTick,        // a slice edge passing the wheel's pointer
    WheelPrize,
}

/// <summary>
/// Which clip(s) and volume each Sound uses. Swap clips or tune volumes in the Inspector;
/// the builder only adds entries for Sounds the asset doesn't have yet.
/// With several clips, one is picked at random each time, so repeats don't sound mechanical.
/// </summary>
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Word Wheel/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public Sound sound;
        public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 1f;
    }

    public Entry[] entries = new Entry[0];

    public Entry Get(Sound sound) => Array.Find(entries, e => e.sound == sound);
}
