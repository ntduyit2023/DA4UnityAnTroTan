using UnityEngine;

namespace Ha
{
    /// <summary>
    /// LÕI AudioManager — Singleton TỰ ĐỘNG KHỞI TẠO (Auto-Create).
    /// Dù Scene SANH hay MAP thiếu GameObject "Audio", script tự động tạo ngay lập tức,
    /// ĐẢM BẢO 100% KHÔNG BAO GIỜ BỊ MẤT ÂM THANH KHI VÀO GAME Ở BẤT KỲ SCENE NÀO!
    /// </summary>
    public partial class AudioManager : MonoBehaviour
    {
        private static AudioManager _instance;

        /// <summary>
        /// Singleton Property tự tạo GameObject "Audio" nếu Scene chưa có.
        /// </summary>
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindObjectOfType<AudioManager>();
                    if (_instance == null)
                    {
                        var prefab = Resources.Load<GameObject>("AudioSystem");
                        if (prefab != null)
                        {
                            GameObject go = Object.Instantiate(prefab);
                            go.name = "Audio";
                            _instance = go.GetComponent<AudioManager>();
                            DontDestroyOnLoad(go);
                            Debug.Log("[AudioManager] 🔊 Tự động khởi tạo Audio từ Resources/AudioSystem prefab thành công!");
                        }
                        else
                        {
                            GameObject go = new GameObject("Audio");
                            _instance = go.AddComponent<AudioManager>();
                            DontDestroyOnLoad(go);
                            Debug.Log("[AudioManager] 🔊 Tự động tạo GameObject 'Audio' vì Scene chưa có!");
                        }
                    }
                }
                if (_instance != null)
                {
                    _instance.EnsureClipsLoaded();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("=== Audio Sources ===")]
        [Tooltip("AudioSource phát nhạc nền")]
        public AudioSource bgmSource;

        [Tooltip("AudioSource phát hiệu ứng âm thanh (chém, skill, nhảy...)")]
        public AudioSource sfxSource;

        [Tooltip("AudioSource dành riêng cho tiếng chạy (lặp lại liên tục)")]
        public AudioSource runSource;

        [Header("=== Nhạc Nền (BGM) ===")]
        [Tooltip("Danh sách nhạc nền, ví dụ: nen 1, nen 2")]
        public AudioClip[] bgmClips;

        private float originalBgmVolume = 1f;

        // ──────────────────────────────────────────
        public void EnsureClipsLoaded()
        {
            if (archer_attackClip != null && swordsman_attackClip != null) return;

            var prefab = Resources.Load<GameObject>("AudioSystem");
            if (prefab != null)
            {
                var template = prefab.GetComponent<AudioManager>();
                if (template != null)
                {
                    template.SyncClipsTo(this);
                }
            }
        }

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);

                if (GetComponent<Ha.EnemySoundController>() != null)
                {
                    Debug.LogError("🚨 LỖI SETUP: Bạn đã gắn script AudioManager vào con quái! Hãy xóa nó khỏi con quái.");
                }

                EnsureClipsLoaded();
                InitAudioSources();
                InitResultMusicSource();
            }
            else if (_instance != this)
            {
                // Instance đã tồn tại (từ Scene cũ mang sang)
                // Đồng bộ các file audio được kéo từ Inspector của Scene mới vào Instance!
                SyncClipsTo(_instance);
                _instance.EnsureClipsLoaded();
                Destroy(gameObject);
            }
        }

        private void OnEnable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            StopRunning();
        }

        private void InitAudioSources()
        {
            if (bgmSource != null && bgmSource.gameObject != this.gameObject) bgmSource = null;
            if (bgmSource == null)
            {
                bgmSource = GetComponent<AudioSource>();
                if (bgmSource == null) bgmSource = gameObject.AddComponent<AudioSource>();
            }
            bgmSource.spatialBlend = 0f;
            bgmSource.playOnAwake = false;
            originalBgmVolume = bgmSource.volume > 0 ? bgmSource.volume : 1f;

            if (sfxSource != null && sfxSource.gameObject != this.gameObject) sfxSource = null;
            if (sfxSource == null)
            {
                AudioSource[] sources = GetComponents<AudioSource>();
                if (sources.Length > 1) sfxSource = sources[1];
                else sfxSource = gameObject.AddComponent<AudioSource>();
            }
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = 1f;
            sfxSource.mute = false;

            if (runSource != null && runSource.gameObject != this.gameObject) runSource = null;
            if (runSource == null)
            {
                AudioSource[] sources = GetComponents<AudioSource>();
                if (sources.Length > 2) runSource = sources[2];
                else runSource = gameObject.AddComponent<AudioSource>();
            }
            runSource.spatialBlend = 0f;
            runSource.volume = 1f;
            runSource.mute = false;
        }

        /// <summary>
        /// Đồng bộ tự động tất cả AudioClip từ GameObject "Audio" của Scene mới vào Singleton Instance duy nhất.
        /// </summary>
        private void SyncClipsTo(AudioManager target)
        {
            if (target == null || target == this) return;

            System.Type type = typeof(AudioManager);
            System.Reflection.FieldInfo[] fields = type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            int syncedCount = 0;
            foreach (var field in fields)
            {
                if (field.FieldType == typeof(AudioClip))
                {
                    AudioClip clip = (AudioClip)field.GetValue(this);
                    if (clip != null)
                    {
                        field.SetValue(target, clip);
                        syncedCount++;
                    }
                }
                else if (field.FieldType == typeof(AudioClip[]))
                {
                    AudioClip[] clips = (AudioClip[])field.GetValue(this);
                    if (clips != null && clips.Length > 0)
                    {
                        field.SetValue(target, clips);
                        syncedCount++;
                    }
                }
            }

            if (syncedCount > 0)
            {
                Debug.Log($"[AudioManager] 🔄 Đã đồng bộ {syncedCount} clip âm thanh từ Scene mới vào AudioManager Singleton.");
            }
        }

        private void Start()
        {
        }

        // ──────────────────────────────────────────
        #region Nhạc Nền (BGM)

        public void PlayBGM(int index)
        {
            if (bgmClips == null || bgmClips.Length == 0)
            {
                return;
            }

            if (index >= 0 && index < bgmClips.Length)
            {
                if (bgmSource.isPlaying && bgmSource.clip != bgmClips[index])
                {
                    StartCoroutine(CrossfadeBGM(bgmClips[index], 2f));
                }
                else
                {
                    bgmSource.clip = bgmClips[index];
                    bgmSource.loop = true;
                    bgmSource.volume = originalBgmVolume;
                    bgmSource.Play();
                }
            }
        }

        private System.Collections.IEnumerator CrossfadeBGM(AudioClip nextClip, float fadeDuration)
        {
            float targetVolume = originalBgmVolume;
            float currentVolume = bgmSource.volume;

            float t = 0;
            while (t < (fadeDuration / 2f))
            {
                t += Time.unscaledDeltaTime;
                bgmSource.volume = Mathf.Lerp(currentVolume, 0f, t / (fadeDuration / 2f));
                yield return null;
            }

            bgmSource.volume = 0f;
            bgmSource.Stop();

            bgmSource.clip = nextClip;
            bgmSource.loop = true;
            bgmSource.Play();

            t = 0;
            while (t < (fadeDuration / 2f))
            {
                t += Time.unscaledDeltaTime;
                bgmSource.volume = Mathf.Lerp(0f, targetVolume, t / (fadeDuration / 2f));
                yield return null;
            }

            bgmSource.volume = targetVolume;
        }

        public void StopBGM()
        {
            if (bgmSource != null && bgmSource.isPlaying)
                bgmSource.Stop();
        }

        #endregion

        // ──────────────────────────────────────────
        #region Hàm PlaySFX Dùng Chung

        public void PlaySFX(AudioClip clip)
        {
            if (clip == null) return;

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.spatialBlend = 0f;
                sfxSource.volume = 1f;
            }

            sfxSource.mute = false;
            if (sfxSource.volume <= 0.05f) sfxSource.volume = 1f;

            sfxSource.PlayOneShot(clip);
            Debug.Log($"[AudioManager] 🔊 Đã phát âm thanh: {clip.name}");
        }

        #endregion
    }
}
