using UnityEngine;
using System.Collections;

namespace Ha
{
    /// <summary>
    /// MENU / KẾT THÚC GAME AUDIO DATA — Nhạc nền Menu, Win, Lose.
    ///
    /// Đây là partial class của AudioManager — Unity xem đây là 1 class duy nhất.
    /// Mọi hàm trong file này gọi được qua: AudioManager.Instance.PlayXxx()
    ///
    /// Clip cần kéo vào Inspector (trên GameObject Audio):
    ///   • menuBGMClip   → nền menu.mp3
    ///   • winMusicClip  → WinMusic.mp3
    ///   • lostMusicClip → LostMusic.mp3
    ///
    /// CÁC NƠI SẼ GỌI:
    ///   • Menu Scene load   → AudioManager.Instance.PlayMenuBGM()
    ///   • WinLoseUI.cs      → AudioManager.Instance.PlayWinMusic()
    ///                         AudioManager.Instance.PlayLostMusic()
    ///   
    /// CÁCH GẮN VÀO SCENE:
    ///   1. Chọn GameObject Audio (AudioManager) trong Hierarchy.
    ///   2. Inspector sẽ hiện section "── Nhạc Menu & Kết Thúc ──" bên dưới.
    ///   3. Kéo các AudioClip từ Assets/Sprites/Ha/audio vào đúng slot.
    /// </summary>
    public partial class AudioManager
    {
        // ══════════════════════════════════════════════════════
        //  KHAI BÁO CLIP (kéo thả trong Inspector)
        // ══════════════════════════════════════════════════════

        [Header("── Nhạc Menu & Kết Thúc ─────────────")]
        [Tooltip("Nhạc nền phát trong scene Menu — kéo file 'nền menu.mp3' vào đây")]
        public AudioClip menuBGMClip;       // Assets/Sprites/Ha/audio/nền menu.mp3

        [Tooltip("Nhạc phát khi Victory UI hiện ra — kéo file 'WinMusic.mp3' vào đây")]
        public AudioClip winMusicClip;      // Assets/Sprites/Ha/audio/WinMusic.mp3

        [Tooltip("Nhạc phát khi Lose UI hiện ra — kéo file 'LostMusic.mp3' vào đây")]
        public AudioClip lostMusicClip;     // Assets/Sprites/Ha/audio/LostMusic.mp3

        // AudioSource riêng để phát Win/Lost (không dùng bgmSource, tránh loop)
        // Được tạo tự động trong Awake nếu chưa có
        private AudioSource resultMusicSource;

        // ══════════════════════════════════════════════════════
        //  KHỞI TẠO resultMusicSource
        //  (gọi từ Awake của AudioManager.cs qua partial)
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// Gọi trong Awake() của AudioManager để tạo AudioSource phát nhạc kết quả.
        /// </summary>
        private void InitResultMusicSource()
        {
            // Tạo thêm 1 AudioSource chuyên dụng cho Win/Lose music
            resultMusicSource = gameObject.AddComponent<AudioSource>();
            resultMusicSource.spatialBlend = 0f;    // 2D — phát toàn màn hình
            resultMusicSource.playOnAwake  = false;
            resultMusicSource.loop         = false;  // Win/Lose chỉ phát 1 lần
            resultMusicSource.volume       = 1f;
        }

        // ══════════════════════════════════════════════════════
        //  HÀM PHÁT ÂM THANH
        // ══════════════════════════════════════════════════════

        #region Nhạc Menu

        /// <summary>
        /// Phát nhạc nền Menu (loop). Gọi từ scene Menu khi Start().
        /// Nếu đang phát bài khác sẽ crossfade.
        /// Gọi: AudioManager.Instance.PlayMenuBGM()
        /// </summary>
        public void PlayMenuBGM()
        {
            if (menuBGMClip == null)
            {
                Debug.LogWarning("[AudioManager] menuBGMClip chưa được gán! Kéo 'nền menu.mp3' vào Inspector.");
                return;
            }

            if (bgmSource.isPlaying && bgmSource.clip != menuBGMClip)
                StartCoroutine(CrossfadeToBGM(menuBGMClip, 1f));
            else if (!bgmSource.isPlaying)
            {
                bgmSource.clip   = menuBGMClip;
                bgmSource.loop   = true;
                bgmSource.volume = originalBgmVolume;
                bgmSource.Play();
            }
        }

        #endregion

        #region Nhạc Kết Thúc (Win / Lose)

        /// <summary>
        /// Dừng toàn bộ nhạc nền BGM + nhạc kết quả đang chạy.
        /// Gọi nội bộ trước khi phát Win/Lose music.
        /// </summary>
        private void StopAllMusicForResult()
        {
            StopAllCoroutines();            // Dừng crossfade nếu đang chạy
            StopBGM();                      // Dừng nhạc nền BGM
            if (resultMusicSource != null && resultMusicSource.isPlaying)
                resultMusicSource.Stop();   // Dừng nhạc kết quả cũ nếu đang có
        }

        /// <summary>
        /// Phát nhạc chiến thắng khi Victory UI hiện ra.
        /// Gọi từ WinLoseUI.ShowVictory():
        ///   AudioManager.Instance.PlayWinMusic()
        /// </summary>
        public void PlayWinMusic()
        {
            if (winMusicClip == null)
            {
                Debug.LogWarning("[AudioManager] winMusicClip chưa được gán! Kéo 'WinMusic.mp3' vào Inspector.");
                return;
            }

            StopAllMusicForResult();

            if (resultMusicSource != null)
            {
                resultMusicSource.clip = winMusicClip;
                resultMusicSource.Play();
            }
        }

        /// <summary>
        /// Phát nhạc thất bại khi Lose UI hiện ra.
        /// Gọi từ WinLoseUI.ShowGameOver():
        ///   AudioManager.Instance.PlayLostMusic()
        /// </summary>
        public void PlayLostMusic()
        {
            if (lostMusicClip == null)
            {
                Debug.LogWarning("[AudioManager] lostMusicClip chưa được gán! Kéo 'LostMusic.mp3' vào Inspector.");
                return;
            }

            StopAllMusicForResult();

            if (resultMusicSource != null)
            {
                resultMusicSource.clip = lostMusicClip;
                resultMusicSource.Play();
            }
        }

        #endregion

        // ══════════════════════════════════════════════════════
        //  CROSSFADE HELPER (dùng chung với PlayMenuBGM)
        // ══════════════════════════════════════════════════════

        private IEnumerator CrossfadeToBGM(AudioClip nextClip, float fadeDuration)
        {
            float target = originalBgmVolume;

            // Fade out
            float t = 0f;
            float startVol = bgmSource.volume;
            while (t < fadeDuration * 0.5f)
            {
                t += Time.unscaledDeltaTime;
                bgmSource.volume = Mathf.Lerp(startVol, 0f, t / (fadeDuration * 0.5f));
                yield return null;
            }
            bgmSource.Stop();

            // Đổi clip
            bgmSource.clip  = nextClip;
            bgmSource.loop  = true;
            bgmSource.volume = 0f;
            bgmSource.Play();

            // Fade in
            t = 0f;
            while (t < fadeDuration * 0.5f)
            {
                t += Time.unscaledDeltaTime;
                bgmSource.volume = Mathf.Lerp(0f, target, t / (fadeDuration * 0.5f));
                yield return null;
            }
            bgmSource.volume = target;
        }
    }
}
