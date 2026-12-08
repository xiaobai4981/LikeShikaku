using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Collections.Generic;
using UnityEngine;

namespace MainScene.BattlePart.UI
{
    public enum E_GameSound
    {
        Click,
        Deploy,
        Remove,
        Error,
        Hint,
        Victory,
        Defeat
    }

    // 所有声音随场景回收；首次交互后才启动音乐，适应小游戏的音频启动时机。
    public sealed class GameAudio : MonoBehaviour
    {
        private AudioSource m_music;
        private AudioSource m_effects;
        private readonly Dictionary<E_GameSound, AudioClip> m_clips = new Dictionary<E_GameSound, AudioClip>();
        private bool m_started;
        private bool m_suspended;
        private float m_lastPlay = -1;
        private E_GameSound m_lastSound;
        private readonly List<AsyncOperationHandle<AudioClip>> m_handles = new List<AsyncOperationHandle<AudioClip>>();

        private async UniTask<AudioClip> LoadClip(string name)
        {
            var handle = Addressables.LoadAssetAsync<AudioClip>("Shikaku/Audio/" + name);
            m_handles.Add(handle);
            return await handle;
        }

        public async UniTask Init()
        {
            m_music = gameObject.AddComponent<AudioSource>();
            m_effects = gameObject.AddComponent<AudioSource>();
            m_music.playOnAwake = m_effects.playOnAwake = false;
            m_music.loop = true;
            m_music.clip = await LoadClip("Camp");
            foreach (E_GameSound sound in System.Enum.GetValues(typeof(E_GameSound)))
            {
                m_clips[sound] = await LoadClip(sound.ToString());
            }

            GamePreferences.Changed += Refresh;
            Refresh();
        }

        public void Play(E_GameSound sound)
        {
            m_started = true;
            Refresh();
            if (m_suspended || !GamePreferences.Sound || !m_effects)
            {
                return;
            }

            if (m_lastSound == sound && Time.unscaledTime - m_lastPlay < .06f)
            {
                return;
            }

            m_lastSound = sound;
            m_lastPlay = Time.unscaledTime;
            if (m_clips.TryGetValue(sound, out var clip) && clip)
            {
                m_effects.PlayOneShot(clip, sound == E_GameSound.Click ? .45f : .7f);
            }
        }

        private void Refresh()
        {
            if (!m_music)
            {
                return;
            }

            if (!GamePreferences.Sound && m_effects)
            {
                m_effects.Stop();
            }

            m_music.volume = .80f;
            if (m_started && !m_suspended && GamePreferences.Music && m_music.clip)
            {
                if (!m_music.isPlaying)
                {
                    m_music.UnPause();
                    if (!m_music.isPlaying)
                    {
                        m_music.Play();
                    }
                }
            }
            else
            {
                m_music.Pause();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            m_suspended = paused;
            if (paused && m_effects)
            {
                m_effects.Stop();
            }

            Refresh();
        }

        private void OnApplicationFocus(bool focused)
        {
            OnApplicationPause(!focused);
        }

        private void OnDestroy()
        {
            GamePreferences.Changed -= Refresh;
            if (m_music)
            {
                m_music.Stop();
                Destroy(m_music);
            }

            if (m_effects)
            {
                m_effects.Stop();
                Destroy(m_effects);
            }
            foreach (var handle in m_handles)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            m_handles.Clear();
        }
    }
}
