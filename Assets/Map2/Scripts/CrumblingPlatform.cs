using System.Collections;
using UnityEngine;

namespace InfernalDepths
{
    public sealed class CrumblingPlatform : MonoBehaviour
    {
        public float warning=.8f,recovery=3;
        public Collider2D surface;
        public SpriteRenderer visual;
        public bool IsCollapsed {get;private set;}
        Coroutine routine;
        void OnCollisionEnter2D(Collision2D collision)
        {
            if(collision.gameObject.CompareTag("Player") && routine==null && collision.transform.position.y>transform.position.y)
                routine=StartCoroutine(Collapse());
        }
        public void Trigger()
        {
            if(routine==null) routine=StartCoroutine(Collapse());
        }
        IEnumerator Collapse()
        {
            float end=Time.time+warning;
            while(Time.time<end)
            {
                if(visual) visual.color=Color.Lerp(Color.white,new Color(1,.25f,.12f),Mathf.PingPong(Time.time*8,1));
                yield return null;
            }
            IsCollapsed=true;
            surface.enabled=false;
            visual.enabled=false;
            yield return new WaitForSeconds(recovery);
            ResetPlatform();
        }
        public void ResetPlatform()
        {
            StopAllCoroutines();
            IsCollapsed=false;
            if(surface) surface.enabled=true;
            if(visual) { visual.enabled=true; visual.color=Color.white; }
            routine=null;
        }
        void OnDisable() { StopAllCoroutines(); ResetPlatform(); }
    }
}
