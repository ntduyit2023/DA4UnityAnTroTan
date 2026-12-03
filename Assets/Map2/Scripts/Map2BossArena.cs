using UnityEngine;

namespace InfernalDepths
{
    public sealed class Map2BossArena : MonoBehaviour
    {
        public BossHealth boss;
        public GameObject entryGate,exitGate;
        bool entered,finished;
        void Start()
        {
            if(Map2Session.Instance && Map2Session.Instance.state.bossDefeated) Complete();
            else if(boss) boss.gameObject.SetActive(false);
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if(entered || finished || !other.GetComponentInParent<Nhan.PlayerHealth>()) return;
            entered=true;
            if(entryGate) entryGate.SetActive(true);
            if(boss) boss.gameObject.SetActive(true);
            Map2Session.Instance?.Show("Thủ vệ Trái Tim Núi Lửa · Né các vòi lửa cảnh báo",5);
        }
        void Update()
        {
            if(entered && !finished && (!boss || boss.IsDead)) Complete();
            if(!boss || !Map2Session.Instance || !Map2Session.Instance.Player) return;
            var ai=boss.GetComponent<BossAI>();
            if(ai) ai.player=Map2Session.Instance.Player;
        }
        public void ResetEncounter()
        {
            if(finished || !entered) return;
            entered=false;
            if(entryGate) entryGate.SetActive(false);
            if(boss)
            {
                var health=typeof(BossHealth).GetField("currentHealth",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                health?.SetValue(boss,boss.maxHealth);
                boss.gameObject.SetActive(false);
                var animator=boss.GetComponent<Animator>();
                if(animator) animator.Rebind();
            }
        }
        public void Complete()
        {
            if (finished) return;
            finished=true;
            if(entryGate) entryGate.SetActive(false);
            if(exitGate) exitGate.SetActive(false);
            Map2Session.Instance?.MarkBossDefeated();
        }
    }
}
