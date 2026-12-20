using UnityEngine;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [field:SerializeField] public AudioClip shootSfx { get; private set; }
    [field:SerializeField] public AudioClip reloadSfx { get; private set; }
    [field:SerializeField] public AudioClip doorOpenSfx { get; private set; }
    [field:SerializeField] public AudioClip doorCloseSfx { get; private set; }
    [field:SerializeField] public AudioClip propSwapSfx { get; private set; }
    [field:SerializeField] public AudioClip propInvisSfx { get; private set; }
    [field:SerializeField] public AudioClip propTauntSfx { get; private set; }
    [field:SerializeField] public AudioClip explosionSfx { get; private set; }
    
    [SerializeField] AudioClip[] footstepsSfx;
    [SerializeField] GameObject audioSourcePrefab;
    [SerializeField] float sfxVolume;
    [SerializeField] float sfxDestroyDelay;
    [SerializeField] float musicVolume;

    List<AudioClip> footstepSfxBag = new List<AudioClip>();
    List<AudioSource> sfxAudioSources = new List<AudioSource>();
    List<AudioSource> musicAudioSources = new List<AudioSource>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }

    public void PlaySfx(AudioClip clip, Transform parent, bool isMusic = false)
    {
        sfxAudioSources.RemoveAll(source => source == null);
        musicAudioSources.RemoveAll(source => source == null);

        GameObject audioSourceObject = Instantiate(audioSourcePrefab, parent);
        AudioSource audioSource = audioSourceObject.GetComponent<AudioSource>();
        audioSource.clip = clip;
        audioSource.volume = isMusic ? musicVolume : sfxVolume;

        if (isMusic)
        {
            musicAudioSources.Add(audioSource);
        }
        else
        {
            sfxAudioSources.Add(audioSource);
        }

        audioSource.Play();
        Destroy(audioSourceObject, sfxDestroyDelay);
    }

    public AudioClip GetFootstepSfx()
    {
        if (footstepSfxBag.Count == 0)
        {
            footstepSfxBag.AddRange(footstepsSfx);
        }

        int randomIndex = Random.Range(0, footstepSfxBag.Count);
        AudioClip selectedClip = footstepSfxBag[randomIndex];
        footstepSfxBag.RemoveAt(randomIndex);

        return selectedClip;
    }

    public void SetSfxVolume(float volume)
    {
        sfxVolume = volume;
        UpdateAudioSoures(sfxAudioSources, sfxVolume);
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = volume;
        UpdateAudioSoures(musicAudioSources, musicVolume);
    }

    void UpdateAudioSoures(List<AudioSource> audioSources, float volume)
    {
        foreach (AudioSource audioSource in audioSources)
        {
            if (audioSource != null)
            {
                audioSource.volume = volume;
            }
        }
    }

    public float GetSfxVolume()
    {
        return sfxVolume;
    }

    public float GetMusicVolume()
    {
        return musicVolume;
    }
}
