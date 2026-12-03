using System.Collections.Generic;
using Nhan;
using UnityEngine;

namespace InfernalDepths
{
    public sealed class LavaHazard : MonoBehaviour
    {
        [Min(0.1f)] public float damageInterval=1;
        public int damage=18;
        public bool returnToCheckpoint;
        public bool active=true;
        readonly Dictionary<int,float> nextDamage=new Dictionary<int,float>();
        public int DamageApplications {get;private set;}

        void OnTriggerEnter2D(Collider2D other) { Apply(other); }
        void OnTriggerStay2D(Collider2D other) { Apply(other); }

        public void Apply(Collider2D other)
        {
            if(!active || !other) return;
            var hp=other.GetComponentInParent<PlayerHealth>();
            if(!hp || hp.isDead || !hp.CompareTag("Player")) return;
            int id=hp.GetInstanceID();
            if(nextDamage.TryGetValue(id,out float next) && Time.time<next) return;
            nextDamage[id]=Time.time+damageInterval;
            DamageApplications++;
            if(returnToCheckpoint || hp.CurrentHealth<=damage)
            {
                Map2Session.Instance?.Respawn(true);
                return;
            }
            hp.TakeDamage(damage);
        }
    }
}
