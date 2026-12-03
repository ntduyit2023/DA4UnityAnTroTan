using UnityEngine;

namespace Nhan
{
    [AddComponentMenu("Game/Key Pickup")]
    public class KeyPickup : MonoBehaviour
    {
        public int keyAmount = 1;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                if (SkillTreeManager.Instance != null)
                {
                    SkillTreeManager.Instance.AddKeys(keyAmount);
                }
                Game.Audio.GameSFX.PlayKeyPickup();
                Destroy(gameObject);
            }
        }
    }
}
