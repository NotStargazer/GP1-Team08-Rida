using System;
using System.Collections.Generic;
using Global;
using UnityEngine;
using UnityEngine.Audio;

//ALWAYS ADD KEYS TO THE BOTTOM OR THINGS WILL FALL OUT OF ORDER
public enum SoundEffectKey
{
    BallBounce,
    CommentatorGibberish,
    CommentatorSane,
    CrowdReaction,
    PlayerJump,
    PlayerLand,
    PlayerSwing,
    Referee,
    ConfettiPop,
    ExitMenu,
    SelectMenu,
    Goal,
    Win,
    CommentatorSaneEnd,
    BackgroundSliding,
    OpeningCountDown,
}

public enum MusicKey
{
    Ambiance,
    Game,
}

public class AudioManager : SingletonBehaviour<AudioManager>
{
    public readonly struct Audio
    {
        public Audio(Guid guid)
        {
            _guid = guid;
        }

        private readonly Guid _guid;
        public bool Valid => Instance._runningSources.ContainsKey(_guid);

        public void Stop()
        {
            Instance.StopSource(_guid);
        }
    }

    [Serializable]
    private struct AudioReference<T> where T: Enum
    {
        public AudioResource Resource;
        public T Key;
    }
    
    [SerializeField] private AudioReference<SoundEffectKey>[] _sfx;
    [SerializeField] private AudioReference<MusicKey>[] _music;
    [Range(1, 64)] [SerializeField] private int _channels;

    private Dictionary<SoundEffectKey, AudioResource> _sfxResources;
    private Dictionary<MusicKey, AudioResource> _musicResources;

    private Stack<AudioSource> _availableChannels;
    private Dictionary<Guid, AudioSource> _runningSources;
    private List<Guid> _markedForStop;
    
    private void Update()
    {
        if (_runningSources.Count == 0)
        {
            return;
        }
        
        foreach (var (guid, source) in _runningSources)
        {
            if (!source.isPlaying)
            {
                _markedForStop.Add(guid);
            }
        }

        foreach (var guid in _markedForStop)
        {
            var s = _runningSources[guid];
            _availableChannels.Push(s);
            _runningSources.Remove(guid);
            s.Stop();
            s.gameObject.SetActive(false);
        }
        
        _markedForStop.Clear();
    }

    public static Audio PlaySound(SoundEffectKey key) => Instance.PlaySoundInstance(key);
    private Audio PlaySoundInstance(SoundEffectKey key)
    {
        var channel = GetSource(out var a);
        var resource = _sfxResources[key];
        if (!resource)
        {
            throw new NullReferenceException($"Audio Resource for key {key} is null");
        }
        channel.loop = false;
        channel.resource = resource;
        channel.Play();
        return a;
    }
    
    public static Audio PlayMusic(MusicKey key) => Instance.PlayMusicInstance(key);
    private Audio PlayMusicInstance(MusicKey key)
    {
        var channel = GetSource(out var a);
        var resource = _musicResources[key];
        if (!resource)
        {
            throw new NullReferenceException($"Audio Resource for key {key} is null");
        }
        channel.loop = true;
        channel.resource = resource;
        channel.Play();
        return a;
    }

    private AudioSource GetSource(out Audio a)
    {
        if (_availableChannels.Count > 0)
        {
            var channel = _availableChannels.Pop();
            channel.gameObject.SetActive(true);
            var guid = Guid.NewGuid();
            _runningSources.Add(guid, channel);
            a = new Audio(guid);
            return channel;
        }

        throw new InvalidOperationException("No channels available, consider increasing the number of channels");
    }
    
    private void StopSource(Guid guid)
    {
        _markedForStop.Add(guid);
    }

    public override void Instantiate()
    {
        _sfxResources = new Dictionary<SoundEffectKey, AudioResource>(_sfx.Length);
        _musicResources = new Dictionary<MusicKey, AudioResource>(_music.Length);
        _availableChannels = new Stack<AudioSource>(_channels);
        _runningSources = new Dictionary<Guid, AudioSource>(_channels);
        _markedForStop = new List<Guid>(_channels);
        foreach (var audioReference in _sfx)
        {
            _sfxResources.Add(audioReference.Key, audioReference.Resource);
        }
        foreach (var audioReference in _music)
        {
            _musicResources.Add(audioReference.Key, audioReference.Resource);
        }
        for (var i = 0; i < _channels ; i++)
        {
            var go = new GameObject($"Channel {i}");
            go.transform.parent = transform;
            go.SetActive(false);
            _availableChannels.Push(go.AddComponent<AudioSource>());
        }
    }
}
