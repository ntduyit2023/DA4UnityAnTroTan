using UnityEngine;
namespace InfernalDepths
{
    public sealed class Map2Exit : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if(other.GetComponentInParent<Nhan.PlayerHealth>()) Map2Session.Instance?.Finish();
        }
    }
}
