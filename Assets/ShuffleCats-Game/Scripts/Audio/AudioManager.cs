using ShuffleCats.GameManagers;
using ShuffleCats.Yandex;
using UnityEngine;

namespace ShuffleCats.Audio
{
    public class AudioManager : MonoBehaviour, IGameAudio, IMeowAudio
    {
        public const float DefaultVolume = 0.35f;

        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioClip[] _musicClips;

        [Header("SFX")]
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioClip _meowClip;
        [SerializeField] private float _meowStartTime = 0f;
        [SerializeField] private float _meowMinPitch = 0.92f;
        [SerializeField] private float _meowMaxPitch = 1.08f;
        [SerializeField] private AudioClip _uiClickClip;
        [SerializeField] private AudioClip _winClip;
        [SerializeField] private AudioClip _coinBonusClip;

        private int _currentTrackIndex;
        private bool _wasPlaying;
        private bool _isMuted;

        public float MusicVolume
        {
            get
            {
                return Mathf.Clamp01(PlayerPrefs.GetFloat(SaveKeys.MusicVolume, DefaultVolume));
            }

            set
            {
                PlayerPrefs.SetFloat(SaveKeys.MusicVolume, Mathf.Clamp01(value));
                LocalSave.Save();
                ApplyMusic();
            }
        }

        public float SfxVolume
        {
            get
            {
                return Mathf.Clamp01(PlayerPrefs.GetFloat(SaveKeys.SfxVolume, DefaultVolume));
            }

            set
            {
                PlayerPrefs.SetFloat(SaveKeys.SfxVolume, Mathf.Clamp01(value));
                LocalSave.Save();
                ApplySfx();
            }
        }

        public bool MusicOn
        {
            get
            {
                return PlayerPrefs.GetInt(SaveKeys.Music, 1) == 1;
            }

            set
            {
                int enabledValue;

                if (value)
                {
                    enabledValue = 1;
                }
                else
                {
                    enabledValue = 0;
                }

                PlayerPrefs.SetInt(SaveKeys.Music, enabledValue);
                LocalSave.Save();
                ApplyMusic();
            }
        }

        public bool SfxOn
        {
            get
            {
                return PlayerPrefs.GetInt(SaveKeys.Sfx, 1) == 1;
            }

            set
            {
                int enabledValue;

                if (value)
                {
                    enabledValue = 1;
                }
                else
                {
                    enabledValue = 0;
                }

                PlayerPrefs.SetInt(SaveKeys.Sfx, enabledValue);
                LocalSave.Save();
                ApplySfx();
            }
        }

        public void PlayMeow()
        {
            const float clipEndPaddingSeconds = 0.01f;

            if (_isMuted || _meowClip == null || _sfxSource == null || SfxOn == false)
            {
                return;
            }

            _sfxSource.Stop();
            _sfxSource.clip = _meowClip;
            _sfxSource.time = Mathf.Clamp(_meowStartTime, 0f, Mathf.Max(0f, _meowClip.length - clipEndPaddingSeconds));
            _sfxSource.pitch = UnityEngine.Random.Range(_meowMinPitch, _meowMaxPitch);
            _sfxSource.Play();
        }

        public void OnCloudSaveApplied()
        {
            ApplyMusic();
            ApplySfx();
        }

        public void OnAudioPauseChanged(bool muted)
        {
            if (_isMuted == muted)
            {
                return;
            }

            _isMuted = muted;

            if (_musicSource == null)
            {
                return;
            }

            if (muted)
            {
                _musicSource.Pause();
            }
            else if (MusicOn && HasMusicClips())
            {
                _musicSource.UnPause();
            }

            ApplyMusic();
        }

        public void PlayUIClick() => PlaySfx(_uiClickClip);

        public void PlayWin() => PlaySfx(_winClip);

        public void PlayCoinBonus() => PlaySfx(_coinBonusClip);

        private void Awake()
        {
            YandexSdk.AudioPauseChanged += OnAudioPauseChanged;
            _isMuted = YandexSdk.IsAudioPaused;

            if (_musicSource != null)
            {
                _musicSource.ignoreListenerVolume = true;
                _musicSource.loop = false;
            }

            ApplyMusic();
            ApplySfx();
        }

        private void Update()
        {
            if (_isMuted == false && _musicSource != null && MusicOn && _wasPlaying && _musicSource.isPlaying == false)
            {
                _currentTrackIndex = (_currentTrackIndex + 1) % _musicClips.Length;
                PlayCurrentTrack();
            }
        }

        private void Start()
        {
            ApplyMusic();
        }

        private void OnDestroy() => YandexSdk.AudioPauseChanged -= OnAudioPauseChanged;

        private void PlaySfx(AudioClip clip)
        {
            if (_isMuted || clip == null || _sfxSource == null || SfxOn == false)
            {
                return;
            }

            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(clip);
        }

        private void ApplyMusic()
        {
            if (_musicSource == null)
            {
                return;
            }

            bool musicOn = MusicOn;

            _musicSource.mute = _isMuted || musicOn == false;

            if (musicOn)
            {
                _musicSource.volume = MusicVolume;
            }
            else
            {
                _musicSource.volume = 0f;
            }

            if (musicOn && HasMusicClips())
            {
                if (_isMuted == false && _musicSource.isPlaying == false)
                {
                    PlayCurrentTrack();
                }
            }
            else
            {
                _musicSource.Stop();
                _wasPlaying = false;
            }
        }

        private void PlayCurrentTrack()
        {
            if (_musicSource == null || HasMusicClips() == false)
            {
                return;
            }

            _currentTrackIndex = Mathf.Clamp(_currentTrackIndex, 0, _musicClips.Length - 1);
            AudioClip clip = _musicClips[_currentTrackIndex];

            if (clip == null)
            {
                return;
            }

            _musicSource.clip = clip;
            _musicSource.Play();
            _wasPlaying = true;
        }

        private bool HasMusicClips()
        {
            return _musicClips != null && _musicClips.Length > 0;
        }

        private void ApplySfx()
        {
            if (SfxOn)
            {
                AudioListener.volume = SfxVolume;
            }
            else
            {
                AudioListener.volume = 0f;
            }
        }
    }
}
