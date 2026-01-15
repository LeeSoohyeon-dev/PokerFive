using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;
using System;
using VInspector;

public enum SoundType
{
    BGM,
    
    UI_Click,
    
    Card_Deal,
    Card_Flip,
    Chip_Bet,
    Chip_Win,
    Chip_Lose,
    
    Result_Win,
    Result_Lose,
    
    Card_Select,
    
    Match_Success,
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudioSources();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    [Header("=== 오디오 소스 매핑 ===")]
    [SerializeField]
    private SerializedDictionary<SoundType, AudioSource> audioSources = new();

    [Header("=== 볼륨 설정 ===")]
    [SerializeField, Range(0f, 1f)] 
    private float masterVolume = 1f;

    [SerializeField, Range(0f, 1f)] 
    private float bgmVolume = 0.7f;

    [SerializeField, Range(0f, 1f)] 
    private float sfxVolume = 1f;

    [Header("=== 재생 설정 ===")]
    [SerializeField] 
    private float minPlayInterval = 0.05f;

    private Dictionary<SoundType, float> lastPlayTime = new();
    private bool isMuted;

    private void OnValidate()
    {
        if (Application.isPlaying && audioSources != null && audioSources.Count > 0)
        {
            ApplyVolumeSettings();
        }
    }

    private void InitializeAudioSources()
    {
        foreach (SoundType soundType in Enum.GetValues(typeof(SoundType)))
        {
            if (!audioSources.ContainsKey(soundType) || audioSources[soundType] == null)
            {
                var sourceObj = new GameObject($"AudioSource_{soundType}");
                sourceObj.transform.SetParent(transform);
                var source = sourceObj.AddComponent<AudioSource>();
                source.playOnAwake = false;
                
                source.loop = (soundType == SoundType.BGM);
                
                audioSources[soundType] = source;
            }
            else
            {
                audioSources[soundType].playOnAwake = false;
                audioSources[soundType].loop = (soundType == SoundType.BGM);
            }
        }

        ApplyVolumeSettings();
    }

    private void ApplyVolumeSettings()
    {
        float effectiveMaster = isMuted ? 0f : masterVolume;
        
        foreach (var kvp in audioSources)
        {
            if (kvp.Value == null) continue;
            
            float typeVolume = (kvp.Key == SoundType.BGM) ? bgmVolume : sfxVolume;
            kvp.Value.volume = effectiveMaster * typeVolume;
        }
    }


    public void Play(SoundType soundType)
    {
        if (soundType == SoundType.BGM)
        {
            PlayBGM();
            return;
        }

        PlaySFX(soundType);
    }

    public void PlaySFX(SoundType soundType)
    {
        if (soundType == SoundType.BGM) return;
        if (!CanPlay(soundType)) return;

        if (audioSources.TryGetValue(soundType, out var source) && source != null && source.clip != null)
        {
            source.Play();
            lastPlayTime[soundType] = Time.time;
        }
    }

    public void PlayBGM()
    {
        if (audioSources.TryGetValue(SoundType.BGM, out var source) && source != null && source.clip != null)
        {
            if (source.isPlaying)
                return;

            source.volume = GetEffectiveVolume(bgmVolume);
            source.Play();
        }
    }

    public void StopBGM()
    {
        if (audioSources.TryGetValue(SoundType.BGM, out var source) && source != null)
        {
            source.Stop();
        }
    }

    public void Stop(SoundType soundType)
    {
        if (audioSources.TryGetValue(soundType, out var source) && source != null)
        {
            source.Stop();
        }
    }

    public void StopAll()
    {
        foreach (var kvp in audioSources)
        {
            if (kvp.Value != null)
            {
                kvp.Value.Stop();
            }
        }
    }



    public bool IsMuted => isMuted;

    public float MasterVolume => masterVolume;

    public float BGMVolume => bgmVolume;

    public float SFXVolume => sfxVolume;



    public void PlayCardDeal() => PlaySFX(SoundType.Card_Deal);

    public void PlayCardFlip() => PlaySFX(SoundType.Card_Flip);

    public void PlayChipBet() => PlaySFX(SoundType.Chip_Bet);

    public void PlayChipWin() => PlaySFX(SoundType.Chip_Win);

    public void PlayChipLose() => PlaySFX(SoundType.Chip_Lose);

    public void PlayWin() => PlaySFX(SoundType.Result_Win);

    public void PlayLose() => PlaySFX(SoundType.Result_Lose);

    public void PlayCardSelect() => PlaySFX(SoundType.Card_Select);

    public void PlayClick() => PlaySFX(SoundType.UI_Click);

    public void PlayMatchSuccess() => PlaySFX(SoundType.Match_Success);



    private bool CanPlay(SoundType soundType)
    {
        if (isMuted) return false;

        if (lastPlayTime.TryGetValue(soundType, out float lastTime))
        {
            if (Time.time - lastTime < minPlayInterval)
                return false;
        }

        return true;
    }

    private float GetEffectiveVolume(float baseVolume)
    {
        return isMuted ? 0f : masterVolume * baseVolume;
    }



    [ContextMenu("Test: Play Card Deal")]
    private void TestPlayCardDeal() => PlayCardDeal();

    [ContextMenu("Test: Play Win Sound")]
    private void TestPlayWin() => PlayWin();

    [ContextMenu("Test: Play BGM")]
    private void TestPlayBGM() => PlayBGM();

}
