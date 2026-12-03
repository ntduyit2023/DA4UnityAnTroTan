using UnityEngine;

namespace InfernalDepths
{
    public sealed class FireGeyser : MonoBehaviour
    {
        public enum Phase { Cooldown, Warning, Active }
        [Min(.7f)] public float warning=.9f;
        public float activeDuration=1.25f,cooldown=2.6f,offset;
        public SpriteRenderer visual;
        public LavaHazard hazard;
        public Collider2D damageTrigger;
        public Phase CurrentPhase {get;private set;}
        public bool Active => CurrentPhase==Phase.Active;

        void OnEnable() { Tick(); }
        void Update() { Tick(); }

        public void Tick()
        {
            float time=Mathf.Repeat(Time.time+offset,cooldown+warning+activeDuration);
            CurrentPhase=time<cooldown?Phase.Cooldown:time<cooldown+warning?Phase.Warning:Phase.Active;
            bool burning=Active;
            if(hazard) hazard.active=burning;
            if(damageTrigger) damageTrigger.enabled=burning;
            if(visual)
            {
                visual.enabled=CurrentPhase!=Phase.Cooldown;
                visual.color=burning?new Color(1,.64f,.15f,1):new Color(1,.25f,.05f,.45f+.3f*Mathf.Sin(Time.time*17));
                var scale=visual.transform.localScale;
                scale.y=burning?4.8f:.22f;
                visual.transform.localScale=scale;
                var p=visual.transform.localPosition;
                p.y=scale.y*.5f;
                visual.transform.localPosition=p;
            }
        }
    }
}
