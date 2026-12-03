using UnityEngine;

namespace InfernalDepths
{
    public sealed class Map2MovingPlatform : MonoBehaviour
    {
        public Vector2 low,high;
        public float period=5;
        Rigidbody2D body;
        void Awake() { body=GetComponent<Rigidbody2D>(); }
        void FixedUpdate()
        {
            float t=(1-Mathf.Cos(Time.time*Mathf.PI*2/period))*.5f;
            body.MovePosition(Vector2.Lerp(low,high,t));
        }
        void OnCollisionEnter2D(Collision2D c)
        {
            if(c.gameObject.CompareTag("Player") && c.transform.position.y>transform.position.y)
                c.transform.SetParent(transform,true);
        }
        void OnCollisionExit2D(Collision2D c)
        {
            if(c.transform.parent==transform) c.transform.SetParent(null,true);
        }
    }
}
