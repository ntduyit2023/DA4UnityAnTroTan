using UnityEngine;

namespace InfernalDepths
{
    public sealed class Map2Checkpoint : MonoBehaviour
    {
        public string checkpointId;
        public SpriteRenderer visual;
        void OnTriggerEnter2D(Collider2D other)
        {
            if(!other.GetComponentInParent<Nhan.PlayerHealth>()) return;
            Map2Session.Instance?.ReachCheckpoint(checkpointId);
        }
        void Update()
        {
            if(visual && Map2Session.Instance)
                visual.color=Map2Session.Instance.state.checkpoint==checkpointId?new Color(.55f,1,.78f):new Color(1,.66f,.28f);
        }
    }
}
