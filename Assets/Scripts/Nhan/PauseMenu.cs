using UnityEngine;

namespace Nhan
{

public class PauseMenu : MonoBehaviour
{
    public GameObject Container;

    void Update()
    {
            if (ReviveStonePickup.BlocksInput) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Container.SetActive(true);
            Time.timeScale = 0; 
            Game.Audio.GameSFX.PlayPauseMenuToggle();
        }
    }

    public void ResumeButton()
    {
        Container.SetActive(false);
        Time.timeScale = 1; 
        Game.Audio.GameSFX.PlayPauseMenuToggle();
    }

    public void OptionButton()
    {
        Game.Audio.GameSFX.PlayUIButtonClick();
        // Chờ implement
    }

    public void QuitButton()
    {
        Game.Audio.GameSFX.PlayUIButtonClick();
        // Reset timeScale trước khi về Menu để tránh bị kẹt ở 0
        Time.timeScale = 1f;
        try
        {
            Game.SaveSystem.GameSaveManager.SaveGame();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[PauseMenu] Lỗi SaveGame khi Quit: " + ex.Message);
        }

        if (UnityEngine.Application.CanStreamedLevelBeLoaded("SANH"))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("SANH");
        }
        else if (UnityEngine.Application.CanStreamedLevelBeLoaded("Menu"))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
    }
}

} // end namespace Nhan
