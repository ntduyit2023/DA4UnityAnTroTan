using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

namespace Nhan
{

public class GameManager : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────
    //  SINGLETON
    // ─────────────────────────────────────────────────────────────────
    public static GameManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoEnsureInstance()
    {
        if (Instance == null)
        {
            var existing = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            if (existing != null)
            {
                Instance = existing;
            }
            else
            {
                GameObject go = new GameObject("GameManager");
                go.AddComponent<GameManager>();
                DontDestroyOnLoad(go);
                Debug.Log("[GameManager] 🎮 Tự động khởi tạo GameManager cho Scene!");
            }
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // ─────────────────────────────────────────────────────────────────
    //  TIMER
    // ─────────────────────────────────────────────────────────────────
    [Header("Timer Settings")]
    public TextMeshProUGUI timerText;   // (Tuỳ chọn) Text hiển thị đồng hồ đếm trên HUD
    private float elapsedTime   = 0f;
    private bool  isTimerRunning = false;

    // ─────────────────────────────────────────────────────────────────
    //  KILL COUNTER
    // ─────────────────────────────────────────────────────────────────
    [Header("Kill Counter")]
    private int skeletonsKilled = 0;

    /// <summary>Số Skeleton đã bị tiêu diệt (readonly từ ngoài).</summary>
    public int SkeletonsKilled => skeletonsKilled;

    // ─────────────────────────────────────────────────────────────────
    //  REFERENCE TO WIN/LOSE UI
    // ─────────────────────────────────────────────────────────────────
    [Header("Win / Lose UI")]
    public WinLoseUI winLoseUI;  // Kéo GameObject WinEndUI (có script WinLoseUI) vào đây

    // ─────────────────────────────────────────────────────────────────
    //  UNITY LIFECYCLE
    // ─────────────────────────────────────────────────────────────────
    void Start()
    {
        isTimerRunning = true;

        // Phát nhạc nền gameplay mỗi lần scene MAP load (kể cả sau Play Again).
        // Nếu đang phát nhạc Menu thì sẽ crossfade sang nhạc game tự động.
        if (Ha.AudioManager.Instance != null)
            Ha.AudioManager.Instance.PlayBGM(0);
    }

    void Update()
    {
        if (!isTimerRunning) return;

        elapsedTime += Time.deltaTime;

        if (timerText != null)
            timerText.text = GetFormattedTime();
    }

    // ─────────────────────────────────────────────────────────────────
    //  PUBLIC API
    // ─────────────────────────────────────────────────────────────────

    /// <summary>Tăng kill count lên 1. Được gọi từ EnemyHealth khi quái chết.</summary>
    public void AddKill()
    {
        skeletonsKilled++;
        Debug.Log($"[GameManager] Skeletons Killed: {skeletonsKilled}");
    }

    /// <summary>Dừng đồng hồ (gọi khi Pause / Win / Lose).</summary>
    public void StopTimer()
    {
        isTimerRunning = false;
    }

    /// <summary>Trả về thời gian đã chơi dưới dạng MM:SS.</summary>
    public string GetFormattedTime()
    {
        int minutes = Mathf.FloorToInt(elapsedTime / 60f);
        int seconds = Mathf.FloorToInt(elapsedTime % 60f);
        return string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    /// <summary>Trả về thời gian thô (giây) dạng float.</summary>
    public float GetElapsedTime() => elapsedTime;

    /// <summary>
    /// Gọi khi Boss bị tiêu diệt — dừng đồng hồ và hiển thị màn Victory.
    /// </summary>
    public void TriggerVictory()
    {
        StopTimer();
        if (winLoseUI == null)
            winLoseUI = UnityEngine.Object.FindFirstObjectByType<WinLoseUI>(FindObjectsInactive.Include);

        if (winLoseUI != null)
            winLoseUI.ShowVictory();
        else
            Debug.LogWarning("[GameManager] winLoseUI chưa được gán trong Inspector!");
    }

    /// <summary>
    /// Gọi khi Player chết — dừng đồng hồ và hiển thị màn Game Over.
    /// </summary>
    public void TriggerGameOver()
    {
        StopTimer();
        if (winLoseUI == null)
            winLoseUI = UnityEngine.Object.FindFirstObjectByType<WinLoseUI>(FindObjectsInactive.Include);

        if (winLoseUI != null)
            winLoseUI.ShowGameOver();
        else
            Debug.LogWarning("[GameManager] winLoseUI chưa được gán trong Inspector!");
    }
}

} // end namespace Nhan
