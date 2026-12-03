#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.CharacterSystem;
using Nhan;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfernalDepths
{
    public sealed class Map2SmokeProbe : MonoBehaviour
    {
        readonly List<string> results=new List<string>();
        readonly List<string> exceptions=new List<string>();
        float started;
        bool done;
        string PathToResult => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UnityCLI", "Logs", "Map2_PlayModeTests.txt");
        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            started=Time.realtimeSinceStartup;
            Application.logMessageReceived+=OnLog;
        }
        void Start() {StartCoroutine(Run());}
        void Update()
        {
            if(!done && Time.realtimeSinceStartup-started>80) Finish("TIMEOUT");
        }
        void OnLog(string text,string stack,LogType type)
        {
            if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert) exceptions.Add(text);
        }
        void Check(bool condition,string message)
        {
            results.Add((condition?"PASS ":"FAIL ")+message);
            Debug.Log("[Map2 Test] "+results[results.Count-1]);
        }
        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.8f);
            int frame=Time.frameCount;
            float time=Time.time;
            yield return new WaitForSecondsRealtime(.6f);
            Check(Time.frameCount>frame+3 && Time.time>time+.2f,"Play Mode advances frames and game time");
            var session=Map2Session.Instance;
            Check(session && session.characters && session.characters.characterSlots.Count==3,"3 character manager linked");
            if(!session || !session.characters) {Finish("missing session");yield break;}
            var chars=session.characters;
            for(int i=0;i<3;i++)
            {
                chars.SwitchCharacter(i);
                yield return null;
                Check(chars.ActiveSlot==chars.characterSlots[i],"Class "+i+" is the active playable class");
                var player=chars.ActiveCharacterTransform;
                var hp=player.GetComponent<PlayerHealth>();
                hp.SetHealth(hp.maxHealth);
                player.position=new Vector3(8,3,0);
                var rb=player.GetComponent<Rigidbody2D>();
                rb.linearVelocity=Vector2.zero;
                yield return new WaitForSeconds(.7f);
                Check(player.position.y>1 && player.position.y<4,"Class "+i+" stands on Ground");
                var controller=player.GetComponent<PlayerController>();
                controller.enabled=false;
                float initial=player.position.y;
                rb.linearVelocity=new Vector2(controller.moveSpeed,controller.jumpForce);
                yield return new WaitForSeconds(.3f);
                Check(player.position.y>initial+1,"Class "+i+" jump rises with original physics");
                yield return new WaitForSeconds(.65f);
                Check(player.position.x>12 && player.position.y<initial+.5f,"Class "+i+" lands after 3-tile jump distance");
                rb.linearVelocity=Vector2.zero;
                controller.enabled=true;
            }
            var current=chars.ActiveCharacterTransform;
            var health=current.GetComponent<PlayerHealth>();
            current.position=new Vector3(8,3,0);health.SetHealth(health.maxHealth);
            yield return new WaitForSeconds(1.1f);
            var hazard=FindObjectsByType<LavaHazard>(FindObjectsSortMode.None).First(h=>h.name.StartsWith("Lava "));
            hazard.returnToCheckpoint=false;
            int previous=health.CurrentHealth;
            int applications=hazard.DamageApplications;
            hazard.Apply(current.GetComponent<Collider2D>());
            hazard.Apply(current.GetComponent<Collider2D>());
            Check(health.CurrentHealth<previous && hazard.DamageApplications==applications+1,"Damage interval blocks repeated same-frame damage");
            hazard.returnToCheckpoint=true;
            yield return new WaitForSeconds(hazard.damageInterval+.1f);
            session.ReachCheckpoint("AncientForge");
            current.position=new Vector3(83.5f,-6,0);
            current.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;
            yield return new WaitForSeconds(.25f);
            Check(Vector2.Distance(current.position,new Vector2(125,-1))<4,"Lava trigger respawns at latest checkpoint");
            current.position=new Vector3(125,-45,0);
            yield return new WaitForSeconds(.1f);
            Check(current.position.y>-10,"Fall recovery");
            var jet=FindFirstObjectByType<FireGeyser>();
            jet.offset=jet.cooldown+.01f-Time.time;jet.Tick();
            Check(jet.CurrentPhase==FireGeyser.Phase.Warning && !jet.damageTrigger.enabled,"Geyser warning disables damaging trigger");
            yield return new WaitForSeconds(.5f);
            Check(jet.CurrentPhase==FireGeyser.Phase.Warning,"Geyser warning lasts at least .7 seconds");
            yield return new WaitForSeconds(.5f);
            Check(jet.Active && jet.damageTrigger.enabled,"Geyser active trigger matches visual phase");
            yield return new WaitForSeconds(1.4f);
            Check(!jet.Active && !jet.damageTrigger.enabled,"Geyser cooldown disables trigger");
            var platform=FindFirstObjectByType<CrumblingPlatform>();
            platform.Trigger();yield return new WaitForSeconds(platform.warning+.1f);
            Check(platform.IsCollapsed && !platform.surface.enabled,"Crumbling platform collapses after warning");
            yield return new WaitForSeconds(platform.recovery+.1f);
            Check(!platform.IsCollapsed && platform.surface.enabled,"Crumbling platform recovers");
            foreach(var sw in FindObjectsByType<MagmaSwitch>(FindObjectsSortMode.None))
            {
                sw.Activate();
                Check(sw.shortcut.activeSelf,"Switch "+sw.name+" opens shortcut");
            }
            var json=JsonUtility.ToJson(session.state);
            var saved=JsonUtility.FromJson<Map2Session.State>(json);
            Check(saved.checkpoint=="AncientForge" && saved.switchA && saved.switchB,"Checkpoint/switch state serialization");
            session.savePathOverride=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PathToResult),"Map2_TestState.json");
            session.Save();
            session.state=new Map2Session.State();
            session.ReloadState();
            Check(session.state.checkpoint=="AncientForge" && session.state.switchA && session.state.switchB,"Atomic checkpoint save and reload");
            File.Delete(session.savePathOverride);
            session.savePathOverride=null;
            session.ReachCheckpoint("Temple");
            health.SetHealth(health.maxHealth);
            current.position=new Vector3(278,23,0);
            current.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;
            yield return new WaitForSeconds(.3f);
            var arena=FindFirstObjectByType<Map2BossArena>();
            Check(arena.boss.gameObject.activeSelf && arena.entryGate.activeSelf,"Arena trigger activates boss and seals entry");
            bool projectileSeen=false;
            float deadline=Time.time+4;
            while(Time.time<deadline)
            {
                projectileSeen|=FindObjectsByType<BossFireball>(FindObjectsSortMode.None).Length>0;
                yield return null;
            }
            Check(projectileSeen,"Boss animation emits fire projectile");
            arena.boss.TakeDamage(10000);
            yield return new WaitForSeconds(.3f);
            Check(session.state.bossDefeated && !arena.exitGate.activeSelf,"Boss death opens exit");
            current.position=new Vector3(307,23,0);
            yield return new WaitForSecondsRealtime(.4f);
            Check(session.completed,"Exit trigger completes Map 2");
            Time.timeScale=1;
            SceneManager.LoadScene("MAP");
            yield return new WaitForSecondsRealtime(1.5f);
            var win=FindFirstObjectByType<WinLoseUI>(FindObjectsInactive.Include);
            Check(win,"MAP1 WinLoseUI present");
            if(win) win.NextLevel();
            yield return new WaitForSecondsRealtime(1.5f);
            Check(SceneManager.GetActiveScene().path=="Assets/Map2_Volcanic/Map2_Volcanic.unity","WinLoseUI.NextLevel transitions MAP1 to MAP2");
            Finish("complete");
        }
        void Finish(string reason)
        {
            if(done) return;
            done=true;
            Time.timeScale=1;
            bool success=reason=="complete" && results.All(r=>r.StartsWith("PASS")) && exceptions.Count==0;
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PathToResult));
            File.WriteAllText(PathToResult,(success?"PASS":"FAIL")+" "+reason+"\n"+string.Join("\n",results)+"\nEXCEPTIONS\n"+string.Join("\n",exceptions));
            Debug.Log("[Map2] PLAYMODE_TESTS_"+(success?"PASS":"FAIL"));
            UnityEditor.EditorApplication.isPlaying=false;
        }
        void OnDestroy(){Application.logMessageReceived-=OnLog;}
    }
}
#endif
