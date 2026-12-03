using System;
using System.IO;
using System.Linq;
using Game.CharacterSystem;
using Nhan;
using UnityEngine;

namespace InfernalDepths
{
    public sealed class Map2Session : MonoBehaviour
    {
        [Serializable] public class State
        {
            public int version=1;
            public string checkpoint="Spawn";
            public bool switchA,switchB,bossDefeated;
        }

        public static Map2Session Instance { get; private set; }
        public static bool Testing;
        [Header("Tham chiếu hệ thống cũ")]
        public CharacterManager characters;
        public GameManager game;
        public WinLoseUI victoryUI;
        public Transform spawn;
        public State state=new State();
        public bool completed;
        public string notice;
        float noticeUntil;
        bool respawning;
        [NonSerialized] public string savePathOverride;
        public string SavePath => string.IsNullOrEmpty(savePathOverride)?Path.Combine(Application.persistentDataPath,"map2_infernal_state.json"):savePathOverride;
        public Transform Player => characters ? characters.ActiveCharacterTransform : null;

        void Awake()
        {
            Instance=this;
            Application.runInBackground=true;
            ReloadState();
        }

        public void ReloadState()
        {
            if((Testing && string.IsNullOrEmpty(savePathOverride)) || !File.Exists(SavePath)) return;
            try
            {
                var saved=JsonUtility.FromJson<State>(File.ReadAllText(SavePath));
                if(saved!=null && saved.version==1) state=saved;
            }
            catch(Exception e) { Debug.LogWarning("[Map2] Đọc checkpoint: "+e.Message); }
        }

        System.Collections.IEnumerator Start()
        {
            yield return null;
            yield return null;
            if(!characters) characters=CharacterManager.Instance;
            Respawn(false);
            ApplySwitches();
            Show("HỎA NGỤC DUNG NHAM · Mũi tên di chuyển · Space nhảy",7);
        }

        void Update()
        {
            if(!Player || completed || Time.timeScale == 0f) return;
            if(Player.position.y < -42) Respawn(true);
        }

        public void Show(string message,float duration=3)
        {
            notice=message; noticeUntil=Time.unscaledTime+duration;
        }

        public void ReachCheckpoint(string id)
        {
            if(state.checkpoint==id) return;
            state.checkpoint=id;
            Save();
            Show("Đã thắp checkpoint · "+id);
        }

        public void ActivateSwitch(bool second)
        {
            if(second) state.switchB=true; else state.switchA=true;
            ApplySwitches(); Save();
            Show("Công tắc dung nham đã mở một đường tắt");
        }

        public void ApplySwitches()
        {
            foreach(var gate in FindObjectsByType<MagmaSwitch>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                gate.Apply(state);
        }

        public void MarkBossDefeated()
        {
            if(state.bossDefeated) return;
            state.bossDefeated=true; Save();
            Show("Trái Tim Núi Lửa đã tắt · CHIẾN THẮNG!",8);
            TriggerVictory();
        }

        public void TriggerVictory()
        {
            if (!victoryUI)
                victoryUI = UnityEngine.Object.FindFirstObjectByType<WinLoseUI>(FindObjectsInactive.Include);

            if (!game)
                game = UnityEngine.Object.FindFirstObjectByType<GameManager>();

            if (game != null)
            {
                if (!game.winLoseUI && victoryUI) game.winLoseUI = victoryUI;
                game.TriggerVictory();
            }
            else if (victoryUI != null)
            {
                victoryUI.ShowVictory();
            }
        }

        public void Save()
        {
            if(Testing && string.IsNullOrEmpty(savePathOverride)) return;
            string temporary=SavePath+".tmp";
            try
            {
                File.WriteAllText(temporary,JsonUtility.ToJson(state,true));
                if(File.Exists(SavePath)) File.Replace(temporary,SavePath,null);
                else File.Move(temporary,SavePath);
            }
            catch(Exception e) { Debug.LogWarning("[Map2] Lưu checkpoint: "+e.Message); }
            finally { if(File.Exists(temporary)) File.Delete(temporary); }
        }

        public void Respawn(bool penalize)
        {
            if(respawning || !Player) return;
            respawning=true;
            foreach(var arena in FindObjectsByType<Map2BossArena>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                arena.ResetEncounter();
            foreach(var platform in FindObjectsByType<CrumblingPlatform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                platform.ResetPlatform();
            var marker=GameObject.Find("Gameplay/Spawns/"+state.checkpoint);
            var destination=marker ? marker.transform.position : spawn.position;
            foreach(var slot in characters.characterSlots)
            {
                if(!slot.characterGameObject) continue;
                if(slot.characterGameObject.GetComponentInParent<Map2MovingPlatform>())
                    slot.characterGameObject.transform.SetParent(null,true);
                slot.characterGameObject.transform.position=destination;
                var body=slot.characterGameObject.GetComponent<Rigidbody2D>();
                if(body) { body.linearVelocity=Vector2.zero; body.simulated=true; }
            }
            var health=Player.GetComponent<PlayerHealth>();
            if(health && !health.isDead)
            {
                if(penalize && health.CurrentHealth>10) health.TakeDamage(10);
                else if(health.CurrentHealth<25) health.SetHealth(Mathf.Min(health.maxHealth,25));
            }
            Time.timeScale=1;
            respawning=false;
        }

        public void Finish()
        {
            if(completed) return;
            if(!state.bossDefeated) { Show("Hãy đánh bại thủ vệ trước khi rời đền"); return; }
            completed=true; Save();
            if(game && victoryUI)
            {
                game.winLoseUI=victoryUI;
                game.TriggerVictory();
            }
            else Show("Đã hoàn thành Hỏa Ngục Dung Nham",30);
        }

        void OnGUI()
        {
            var style=new GUIStyle(GUI.skin.box) {fontSize=17,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            GUI.Box(new Rect(12,12,510,42),"HỎA NGỤC · "+state.checkpoint+" · Công tắc "+((state.switchA?1:0)+(state.switchB?1:0))+"/2",style);
            if(Time.unscaledTime<noticeUntil) GUI.Box(new Rect(12,60,620,58),notice,style);
        }

        void OnDestroy() { if(Instance==this) Instance=null; }
    }
}
