using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nhan
{
    public class Menu : MonoBehaviour
    {
        private void Start()
        {
            if (Ha.AudioManager.Instance != null)
                Ha.AudioManager.Instance.PlayMenuBGM();
        }

        public void Play()
        {
            SceneManager.LoadScene("Assets/Scenes/Nhan/SANH.unity");
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}
