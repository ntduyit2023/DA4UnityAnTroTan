using UnityEngine;

namespace InfernalDepths
{
    public sealed class MagmaSwitch : MonoBehaviour
    {
        public bool second;
        public GameObject shortcut;
        public SpriteRenderer indicator;
        bool nearby;
        public void Apply(Map2Session.State state)
        {
            bool open=second?state.switchB:state.switchA;
            if(shortcut) shortcut.SetActive(open);
            if(indicator) indicator.color=open?new Color(.45f,1,.75f):new Color(1,.46f,.15f);
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if(!other.GetComponentInParent<Nhan.PlayerHealth>()) return;
            nearby=true;
            Map2Session.Instance?.Show("Nhấn E để mở đường tắt");
        }
        void OnTriggerExit2D(Collider2D other)
        {
            if(other.GetComponentInParent<Nhan.PlayerHealth>()) nearby=false;
        }
        void Update() { if(nearby && !Nhan.ReviveStonePickup.BlocksInput && Input.GetKeyDown(KeyCode.E)) Activate(); }
        public void Activate() { Map2Session.Instance?.ActivateSwitch(second); }
    }
}
