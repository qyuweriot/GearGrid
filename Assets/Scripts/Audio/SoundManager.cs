using System;
using UnityEngine;

public enum GameSound { Move, Rotate, Blocked, Slide, Goal, Undo, Restart, Hint, UiMove, UiDecide, ChapterTick }

public class SoundManager : MonoBehaviour
{
    private static SoundManager instance;
    public static SoundManager Instance
    {
        get
        {
            if (instance == null)
                instance = new GameObject("SoundManager").AddComponent<SoundManager>();
            return instance;
        }
    }

    // 【音の読み込み・同時発音数】Resources/Sounds/<名前> の音を起動時に読む。12 声を順に使う。
    private const int VoiceCount = 12;
    private const string MutedKey = "Muted";
    // 【音量】素材の音量は -20 dBFS にそろえてあり、その上に掛ける値。聴き比べて決めた（2026-12-07）。
    private const float GoalVolume = 0.398f, RotateVolume = 0.345f, BlockedVolume = 0.473f;
    private const float SlideVolume = 0.259f, MoveVolume = 0.345f, UndoVolume = 0.25f;
    private const float RestartVolume = 0.37f, HintVolume = 0.27f;
    private const float UiMoveVolume = 0.335f, UiDecideVolume = 0.562f, LinkedVoiceVolume = 0.55f;
    // 【章完了の連打の音量】ボタンの数によらない全体の大きさ。呼ぶ側が 1 回ごとに数の平方根で割る（10 面の章で 1 回 0.335）
    private const float ChapterTickVolume = 1.06f;
    // 【回転の音程の揺れ・同時回転の低さ】倍率
    private const float PitchVariation = 0.03f, LinkedPitch = 0.88f, LinkedSecondPitch = 0.94f;

    private AudioClip[][] clips;
    private int[] nextClip;
    private AudioSource[] voices;
    private int nextVoice;
    public bool Muted { get; private set; }
    public event Action SettingsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot() { _ = Instance; }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        Muted = PlayerPrefs.GetInt(MutedKey, 0) != 0;
        voices = new AudioSource[VoiceCount];
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].spatialBlend = 0;
            voices[i].mute = Muted;
        }
        clips = new AudioClip[Enum.GetValues(typeof(GameSound)).Length][];
        nextClip = new int[clips.Length];
        foreach (GameSound sound in Enum.GetValues(typeof(GameSound)))
        {
            var loaded = Resources.LoadAll<AudioClip>("Sounds/" + FolderOf(sound));
            Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
            // 取り込みの初期設定では最初に鳴らすときに読むので、起動時に読んでおく（WebGL で 1 回目が遅れないように）。
            foreach (var clip in loaded) clip.LoadAudioData();
            clips[(int)sound] = loaded;
            if (loaded.Length == 0) Debug.LogWarning($"【効果音】{sound} の音が見つかりません。", this);
        }
    }

    public bool ToggleMute()
    {
        SetMuted(!Muted);
        return Muted;
    }

    public void SetMuted(bool muted)
    {
        Muted = muted;
        foreach (var voice in voices) voice.mute = Muted;
        PlayerPrefs.SetInt(MutedKey, Muted ? 1 : 0);
        PlayerPrefs.Save();
        SettingsChanged?.Invoke();
    }

    // volumeScale: 音量に掛ける倍率（章完了の連打で、ボタンの数に合わせて小さくする）
    public void Play(GameSound sound, bool linked = false, float volumeScale = 1)
    {
        if (Muted || clips[(int)sound].Length == 0) return;
        float volume = sound switch
        {
            GameSound.Goal => GoalVolume, GameSound.Rotate => RotateVolume,
            GameSound.Blocked => BlockedVolume, GameSound.Slide => SlideVolume,
            GameSound.Move => MoveVolume, GameSound.Undo => UndoVolume,
            GameSound.Restart => RestartVolume, GameSound.Hint => HintVolume,
            GameSound.UiMove => UiMoveVolume, GameSound.UiDecide => UiDecideVolume,
            GameSound.ChapterTick => ChapterTickVolume, _ => 0
        } * volumeScale;
        float pitch = sound == GameSound.Rotate ? UnityEngine.Random.Range(1 - PitchVariation, 1 + PitchVariation) : 1;
        if (linked && sound == GameSound.Rotate)
        {
            PlayVoice(sound, volume * LinkedVoiceVolume, pitch * LinkedPitch);
            PlayVoice(sound, volume * LinkedVoiceVolume, pitch * LinkedPitch * LinkedSecondPitch);
        }
        else PlayVoice(sound, volume, pitch);
    }

    private void PlayVoice(GameSound sound, float volume, float pitch)
    {
        var voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.Stop();
        int index = (int)sound;
        voice.clip = clips[index][nextClip[index]];
        nextClip[index] = (nextClip[index] + 1) % clips[index].Length;
        voice.volume = volume;
        voice.pitch = pitch;
        voice.Play();
    }

    private static string FolderOf(GameSound sound) => sound switch
    {
        GameSound.UiMove or GameSound.ChapterTick => "Move", // カーソル移動と章完了の連打は、移動と同じ音を使う。
        _ => sound.ToString()
    };

    private void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
    }
}
