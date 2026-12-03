using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.CharacterSystem;
using InfernalDepths;
using Nhan;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

public static class Map2LevelBuilder
{
    public const string Root="Assets/Map2_Volcanic";
    public const string ScenePath=Root+"/Map2_Volcanic.unity";
    static readonly Dictionary<Vector3Int,TileBase> ground=new Dictionary<Vector3Int,TileBase>();
    static readonly Dictionary<Vector3Int,TileBase> ledges=new Dictionary<Vector3Int,TileBase>();
    static readonly Dictionary<int,int> surface=new Dictionary<int,int>();
    static Dictionary<string,Tile> tiles;
    static Sprite lavaSprite,brickSprite;
    static Tile lavaTile;
    static Transform hazards,interactables,checkpoints,spawns,enemies,bossGroup;
    static int groundLayer;
    public static string LastSummary;

    [MenuItem("Game DHN/Map 2/Build Infernal Depths")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Dừng Play Mode trước khi dựng map");
        if(SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Scene hiện tại còn thay đổi chưa lưu");
        Backup();
        var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        ImportGameplay(scene);
        foreach(var o in scene.GetRootGameObjects())
            if(o.name!="Gameplay" && (o.GetComponentInChildren<EnemyAI>(true) || o.GetComponentInChildren<BossHealth>(true)))
                Object.DestroyImmediate(o);
        foreach(string name in new[]{"Grid","Scenery","Decorations","Markers","Gameplay","Cameras","Map2Labels"})
            DestroyRoot(scene,name);
        // The old preview camera is replaced by the copied gameplay camera.
        var cameras=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).ToArray();
        var main=cameras.FirstOrDefault(c=>c.GetComponent<CinemachineBrain>()) ?? cameras.FirstOrDefault();
        foreach(var c in cameras) if(c!=main) Object.DestroyImmediate(c.gameObject);
        if(!main) main=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(CinemachineBrain)).GetComponent<Camera>();
        var cameraRoot=new GameObject("Cameras").transform;
        main.transform.SetParent(cameraRoot,true);
        main.orthographic=true;main.orthographicSize=6;main.transform.position=new Vector3(9,4,-10);
        main.backgroundColor=new Color(.12f,.075f,.12f);
        main.clearFlags=CameraClearFlags.SolidColor;

        groundLayer=LayerMask.NameToLayer("Ground");
        if(groundLayer<0) throw new Exception("Project thiếu layer Ground");
        tiles=AssetDatabase.LoadAllAssetsAtPath(Root+"/Art/TerrainTiles.asset").OfType<Tile>()
            .ToDictionary(t=>t.sprite.name.Replace("_Sprite",""));
        GeneratePlaceholderArt();
        ground.Clear();ledges.Clear();surface.Clear();
        BuildGeometry();

        var grid=new GameObject("Grid",typeof(Grid));
        var floor=MakeMap("Ground",grid.transform,0,true);
        var oneWay=MakeMap("One-Way Platforms",grid.transform,1,true,true);
        var wall=MakeMap("CaveWall",grid.transform,-10,false);
        var lava=MakeMap("LavaVisual",grid.transform,2,false);
        MakeMap("ForegroundDetails",grid.transform,5,false);
        Apply(floor,ground);Apply(oneWay,ledges);
        BuildBackground(grid.transform,wall);
        var gameplay=new GameObject("Gameplay").transform;
        hazards=Group("Hazards",gameplay);enemies=Group("Enemies",gameplay);
        interactables=Group("Interactables",gameplay);checkpoints=Group("Checkpoints",gameplay);
        bossGroup=Group("BossArena",gameplay);spawns=Group("Spawns",gameplay);
        var lavaObjects=Group("LavaHazard",grid.transform);
        foreach(int x in new[]{32,83,219})
        {
            int y=FloorAt(x);
            for(int dx=0;dx<3;dx++)
            {
                lava.SetTile(new Vector3Int(x+dx,y-2,0),lavaTile);
                lava.SetTile(new Vector3Int(x+dx,y-3,0),lavaTile);
            }
            var o=Trigger("Lava "+x,lavaObjects,new Vector2(x+1.5f,y-1.5f),new Vector2(3,3));
            var h=o.AddComponent<LavaHazard>();h.returnToCheckpoint=true;h.damageInterval=1;
        }
        var abyss=Trigger("Fall Recovery",hazards,new Vector2(153,-43),new Vector2(325,4));
        abyss.AddComponent<LavaHazard>().returnToCheckpoint=true;
        foreach(int x in new[]{24,97,145,202,231,281,295})
            Geyser(x,FloorAt(x)+1);
        foreach(int x in new[]{66,69,72}) Crumble(new Vector2(x,7));
        Lift(new Vector2(175,-2),new Vector2(175,9));
        Lift(new Vector2(213,10),new Vector2(213,16));
        var a=Shortcut("Shortcut A · Forge Bridge",new Vector2(123,-3),new Vector2(8,.5f));
        var b=Shortcut("Shortcut B · Forge Lift Landing",new Vector2(181,10),new Vector2(6,.5f));
        Switch("Magma Switch A",new Vector2(132,-1.6f),false,a);
        Switch("Magma Switch B",new Vector2(170,-1.6f),true,b);
        var spawn=Marker("Spawn",new Vector3(5,3,0));
        Checkpoint("AshPass",new Vector2(18,3));
        Checkpoint("AncientForge",new Vector2(125,-1));
        Checkpoint("Chimney",new Vector2(242,21));
        Checkpoint("Temple",new Vector2(269,23));
        Marker("UpperBranch",new Vector3(76,9,0));
        Marker("Checkpoint",new Vector3(125,-1,0));
        Marker("Exit",new Vector3(307,23,0));
        var session=gameplay.gameObject.AddComponent<Map2Session>();
        session.characters=Object.FindFirstObjectByType<CharacterManager>();
        session.game=Object.FindFirstObjectByType<GameManager>();
        session.victoryUI=Object.FindFirstObjectByType<WinLoseUI>(FindObjectsInactive.Include);
        session.spawn=spawn;
        if(!session.characters || session.characters.characterSlots.Count!=3) throw new Exception("Thiếu CharacterManager 3 class");
        if(session.game && session.victoryUI) session.game.winLoseUI = session.victoryUI;
        PlaceCharacters(session.characters,spawn.position);
        SetupCamera(scene,cameraRoot,main,session.characters);
        foreach(int x in new[]{39,58,91,114,153,177,193,225,259}) SpawnEnemy(x);
        BuildBoss();
        var chestPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Final/TreasureChest.prefab");
        if(chestPrefab)
        {
            foreach(var pos in new[]{new Vector3(103,4,0),new Vector3(133,-10,0)})
            {
                var chest=(GameObject)PrefabUtility.InstantiatePrefab(chestPrefab,interactables);
                chest.name="Optional cache "+pos.x;chest.transform.position=pos;
            }
        }
        var exit=Trigger("Exit",bossGroup,new Vector2(307,23),new Vector2(2,4));
        exit.AddComponent<Map2Exit>();
        SpriteObject("Exit Beacon",exit.transform,brickSprite,Vector3.zero,new Vector2(1,3),new Color(.45f,1,.85f),6);
        Decorate();
        foreach(var c in floor.GetComponents<Collider2D>()) EditorUtility.SetDirty(c);
        floor.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
        floor.GetComponent<CompositeCollider2D>().GenerateGeometry();
        oneWay.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
        oneWay.GetComponent<CompositeCollider2D>().GenerateGeometry();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new Exception("Save Map2 thất bại");
        AssetDatabase.SaveAssets();
        Validate();
        LastSummary="Map2 built: "+ground.Count+" ground tiles, "+ledges.Count+" one-way tiles; 5 zones, 4 checkpoints, 2 switches, 7 geysers.";
        File.WriteAllText(Path.GetFullPath(Root+"/BuildResult.txt"),LastSummary);
        Debug.Log("[Map2] "+LastSummary);
    }

    static void Backup()
    {
        var backupRoot = Path.Combine(Directory.GetCurrentDirectory(), "_UnityBackups");
        var directory = Path.Combine(backupRoot, "Map2_Builder_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
        Directory.CreateDirectory(directory);
        foreach(var path in new[]{ScenePath,ScenePath+".meta","ProjectSettings/EditorBuildSettings.asset"})
            if(File.Exists(path)) File.Copy(path,Path.Combine(directory,Path.GetFileName(path)));
    }

    static void ImportGameplay(Scene target)
    {
        if(target.GetRootGameObjects().Any(g=>g.GetComponentInChildren<CharacterManager>(true))) return;
        var source=EditorSceneManager.OpenScene("Assets/Scenes/Nhan/MAP.unity",OpenSceneMode.Additive);
        var roots=source.GetRootGameObjects();
        var needed=new HashSet<string>(new[]{"CharacterManager","GameManager","InventoryManager","EquipmentManager","SkillTreeManager","CameraTargetManager","PlayerHUDController","WinLoseUI","AudioManager","DamagePopup"});
        foreach(var o in roots)
        {
            if(o.GetComponentInChildren<EnemyAI>(true) || o.GetComponentInChildren<BossHealth>(true)) continue;
            bool use=o.GetComponentsInChildren<Canvas>(true).Any(c=>c.renderMode!=RenderMode.WorldSpace) || o.GetComponentInChildren<EventSystem>(true) ||
                o.GetComponentInChildren<Camera>(true) || o.GetComponentInChildren<CinemachineCamera>(true) ||
                o.GetComponentInChildren<PlayerHealth>(true) ||
                o.GetComponentsInChildren<MonoBehaviour>(true).Any(c=>c && needed.Contains(c.GetType().Name));
            if(use) SceneManager.MoveGameObjectToScene(o,target);
        }
        EditorSceneManager.CloseScene(source,true);
        SceneManager.SetActiveScene(target);
    }

    static void DestroyRoot(Scene scene,string name)
    {
        foreach(var o in scene.GetRootGameObjects().Where(g=>g.name==name)) Object.DestroyImmediate(o);
    }

    static Tile T(int x,int y) => tiles["Terrain_"+x+"_"+y];
    static int FloorAt(int x)
    {
        if(x<50) return x<28?0:1;
        if(x<110) return -6;
        if(x<185) return -4;
        if(x<250) return -2+2*((x-185)/6);
        return 20;
    }

    static void BuildGeometry()
    {
        for(int x=-2;x<=312;x++)
        {
            int y=FloorAt(Mathf.Clamp(x,0,310));surface[x]=y;
            bool pit=new[]{32,83,219}.Any(p=>x>=p && x<p+3);
            int top=pit?y-4:y;
            for(int h=top-5;h<=top;h++) ground[new Vector3Int(x,h,0)]=T(1,h==top?0:h==top-5?2:1);
        }
        // Gentle down-stairs from the ash pass into the lower lava cave.
        for(int x=44;x<56;x++)
        {
            for(int cutY=-13;cutY<8;cutY++) ground.Remove(new Vector3Int(x,cutY,0));
            int y=1-(x-44)/2;
            for(int h=-12;h<=y;h++) ground[new Vector3Int(x,h,0)]=T(1,h==y?0:1);
            surface[x]=y;
        }
        AddLedge(45,48,3);AddLedge(49,52,5);AddLedge(53,65,7);
        AddLedge(75,94,7);AddLedge(95,99,5);AddLedge(100,104,3);AddLedge(105,109,1);
        AddLedge(110,114,-1);
        // Ancient forge: three traversable tiers and a secret side room.
        AddLedge(119,138,2);AddLedge(145,165,2);AddLedge(169,183,2);
        AddLedge(123,136,8);AddLedge(147,164,8);AddLedge(170,182,8);
        AddLedge(112,116,-2);AddLedge(115,119,0);
        AddLedge(137,141,4);AddLedge(140,144,6);AddLedge(144,148,8);
        AddLedge(165,169,4);AddLedge(168,172,6);
        // Secret cave: drop at the 3-tile entrance, then climb back via 2-tile steps.
        for(int x=120;x<=151;x++)
        {
            for(int cutY=-18;cutY<=-4;cutY++) ground.Remove(new Vector3Int(x,cutY,0));
            int y=x<144?-12:-12+2*((x-144)/2+1);
            for(int h=y-4;h<=y;h++) ground[new Vector3Int(x,h,0)]=T(1,h==y?0:1);
        }
        AddLedge(123,151,-4);
        AddLedge(178,184,0);
        for(int x=188;x<248;x+=12) AddLedge(x,x+4,FloorAt(x)+3);
        // Smooth the roof envelope so each zone joins the neighboring cave shell.
        var requiredRoof=new Dictionary<int,int>();
        for(int x=-2;x<=312;x++)
        {
            int under=surface[x]+9;
            if(x>=45&&x<=110) under=Math.Max(under,15);
            if(x>=112&&x<=185) under=Math.Max(under,16);
            if(x>=250) under=37;
            requiredRoof[x]=under;
        }
        for(int x=-2;x<=312;x++)
        {
            int under=requiredRoof.Max(p=>p.Value-Mathf.Abs(x-p.Key));
            for(int y=under;y<under+5+(x/13%2);y++) ground[new Vector3Int(x,y,0)]=T(1,y==under?2:1);
        }
        for(int x=-2;x<=-1;x++) for(int y=-6;y<=13;y++) ground[new Vector3Int(x,y,0)]=T(0,1);
        for(int x=311;x<=312;x++) for(int y=14;y<=42;y++) ground[new Vector3Int(x,y,0)]=T(2,1);
    }

    static void AddLedge(int a,int b,int y)
    {
        for(int x=a;x<=b;x++) ledges[new Vector3Int(x,y,0)]=T(x==a?6:x==b?8:7,0);
    }

    static Tilemap MakeMap(string name,Transform parent,int order,bool collider,bool oneWay=false)
    {
        var o=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));o.transform.SetParent(parent,false);
        o.GetComponent<TilemapRenderer>().sortingOrder=order;
        if(collider)
        {
            o.layer=groundLayer;
            o.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static;
            var tc=o.AddComponent<TilemapCollider2D>();
            var cc=o.AddComponent<CompositeCollider2D>();cc.geometryType=CompositeCollider2D.GeometryType.Polygons;
            tc.compositeOperation=Collider2D.CompositeOperation.Merge;
            if(oneWay) {cc.usedByEffector=true;o.AddComponent<PlatformEffector2D>().useOneWay=true;}
        }
        return o.GetComponent<Tilemap>();
    }

    static void Apply(Tilemap map,Dictionary<Vector3Int,TileBase> cells)
    {
        foreach(var p in cells) map.SetTile(p.Key,p.Value);
        map.CompressBounds();
    }

    static Transform Group(string name,Transform parent)
    {
        var o=new GameObject(name);o.transform.SetParent(parent,false);return o.transform;
    }
    static GameObject Trigger(string name,Transform parent,Vector2 pos,Vector2 size)
    {
        var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.position=pos;
        var c=o.AddComponent<BoxCollider2D>();c.size=size;c.isTrigger=true;return o;
    }
    static SpriteRenderer SpriteObject(string name,Transform parent,Sprite sprite,Vector3 position,Vector2 scale,Color color,int order)
    {
        var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.localPosition=position;
        o.transform.localScale=new Vector3(scale.x,scale.y,1);
        var sr=o.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=color;sr.sortingOrder=order;return sr;
    }

    static Transform Marker(string name,Vector3 position)
    {
        var o=new GameObject(name);o.transform.SetParent(spawns,false);o.transform.position=position;return o.transform;
    }
    static void Checkpoint(string id,Vector2 position)
    {
        Marker(id,position);
        var o=Trigger("Checkpoint "+id,checkpoints,position,new Vector2(2,4));
        var cp=o.AddComponent<Map2Checkpoint>();cp.checkpointId=id;
        cp.visual=SpriteObject("Flame",o.transform,lavaSprite,new Vector3(0,-.8f,0),new Vector2(.6f,1.8f),Color.white,5);
    }
    static void Geyser(int x,float y)
    {
        var o=new GameObject("FireGeyser "+x);o.transform.SetParent(hazards,false);o.transform.position=new Vector3(x+.5f,y,0);
        var visual=SpriteObject("Jet",o.transform,lavaSprite,new Vector3(0,2,0),new Vector2(.75f,4.8f),Color.white,6);
        var box=o.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(.8f,4.8f);box.offset=new Vector2(0,2.4f);
        var h=o.AddComponent<LavaHazard>();h.damage=15;h.damageInterval=1;
        var g=o.AddComponent<FireGeyser>();g.visual=visual;g.hazard=h;g.damageTrigger=box;g.offset=x*.37f;
    }
    static GameObject Shortcut(string name,Vector2 pos,Vector2 size)
    {
        var o=new GameObject(name);o.transform.SetParent(interactables,false);o.transform.position=pos;o.layer=groundLayer;
        o.AddComponent<BoxCollider2D>().size=size;
        SpriteObject("Bridge",o.transform,brickSprite,Vector3.zero,size,Color.white,2);
        o.SetActive(false);return o;
    }
    static void Switch(string name,Vector2 pos,bool second,GameObject bridge)
    {
        var o=Trigger(name,interactables,pos,new Vector2(2.5f,3));
        var s=o.AddComponent<MagmaSwitch>();s.second=second;s.shortcut=bridge;
        s.indicator=SpriteObject("Lever",o.transform,brickSprite,Vector3.zero,new Vector2(.8f,1.3f),new Color(1,.4f,.1f),4);
    }
    static void Crumble(Vector2 pos)
    {
        var o=new GameObject("CrumblingPlatform");o.transform.SetParent(hazards,false);o.transform.position=pos;o.layer=groundLayer;
        var c=o.AddComponent<BoxCollider2D>();c.size=new Vector2(2.7f,.6f);
        var platform=o.AddComponent<CrumblingPlatform>();platform.surface=c;
        platform.visual=SpriteObject("Cracked Bridge",o.transform,brickSprite,Vector3.zero,c.size,Color.white,3);
    }
    static void Lift(Vector2 a,Vector2 b)
    {
        var o=new GameObject("MovingPlatform");o.transform.SetParent(hazards,false);o.transform.position=a;o.layer=groundLayer;
        o.AddComponent<BoxCollider2D>().size=new Vector2(3,.5f);
        o.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;
        var move=o.AddComponent<Map2MovingPlatform>();move.low=a;move.high=b;
        SpriteObject("Basalt Lift",o.transform,brickSprite,Vector3.zero,new Vector2(3,.5f),Color.white,3);
    }

    static void PlaceCharacters(CharacterManager manager,Vector3 spawn)
    {
        foreach(var slot in manager.characterSlots)
        {
            var o=slot.characterGameObject;
            if(!o) throw new Exception("Character slot missing");
            o.transform.position=spawn;
            var pc=o.GetComponent<PlayerController>();
            if(pc) pc.groundLayer=1<<groundLayer;
            var body=o.GetComponent<Rigidbody2D>();
            if(body) body.gravityScale=3;
        }
    }

    static void SetupCamera(Scene scene,Transform parent,Camera main,CharacterManager manager)
    {
        var virtualCamera=Object.FindFirstObjectByType<CinemachineCamera>(FindObjectsInactive.Include);
        if(!virtualCamera) virtualCamera=new GameObject("Player Camera",typeof(CinemachineCamera),typeof(CinemachinePositionComposer)).GetComponent<CinemachineCamera>();
        virtualCamera.transform.SetParent(parent,true);
        virtualCamera.Lens.OrthographicSize=6;
        virtualCamera.Target.TrackingTarget=manager.characterSlots[0].characterGameObject.transform;
        var target=Object.FindFirstObjectByType<CameraTargetManager>();
        if(!target) target=manager.gameObject.AddComponent<CameraTargetManager>();
        target.virtualCamera=virtualCamera;
        foreach(var confiner in virtualCamera.GetComponents<CinemachineConfiner2D>()) Object.DestroyImmediate(confiner);
    }

    static void SpawnEnemy(int x)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Final/Skeleton Enemy.prefab");
        if(!prefab) throw new Exception("Skeleton prefab missing");
        var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab,enemies);
        o.name="Ash Skeleton "+x;o.transform.position=new Vector3(x,FloorAt(x)+2.2f,0);
        var ai=o.GetComponent<EnemyAI>();
        if(ai)
        {
            ai.groundLayer=1<<groundLayer;ai.speed=1.7f;
            ai.pointA=NewPoint(o.transform,"PatrolA",new Vector3(x-2,FloorAt(x)+2,0));
            ai.pointB=NewPoint(o.transform,"PatrolB",new Vector3(x+2,FloorAt(x)+2,0));
            ai.player=null;
        }
    }
    static Transform NewPoint(Transform parent,string name,Vector3 position)
    {
        var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.position=position;return o.transform;
    }

    static void BuildBoss()
    {
        GameObject prefab=null;
        foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"}))
        {
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if(p && p.GetComponent<BossHealth>() && p.GetComponent<BossCombat>()) {prefab=p;break;}
        }
        if(!prefab) throw new Exception("Không có boss prefab hỏa hệ tương thích");
        var boss=(GameObject)PrefabUtility.InstantiatePrefab(prefab,bossGroup);
        boss.name="Infernal Guardian";boss.transform.position=new Vector3(296,23,0);
        var hp=boss.GetComponent<BossHealth>();hp.maxHealth=550;
        var combat=boss.GetComponent<BossCombat>();
        combat.fireballPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Final/Fire-ball_0 1.prefab");
        if(!combat.fireballPrefab) throw new Exception("Boss projectile missing");
        if(!combat.firePoint) combat.firePoint=NewPoint(boss.transform,"FirePoint",boss.transform.position+Vector3.right);
        var ai=boss.GetComponent<BossAI>();
        if(ai)
        {
            ai.player=null;ai.detectionRange=40;
            ai.teleportPoints=new[]{NewPoint(bossGroup,"Teleport West",new Vector3(281,23,0)),NewPoint(bossGroup,"Teleport East",new Vector3(302,23,0))};
        }
        var area=Trigger("Arena Trigger",bossGroup,new Vector2(289,27),new Vector2(34,14));
        var arena=area.AddComponent<Map2BossArena>();arena.boss=hp;
        arena.entryGate=Gate("Arena Entry",new Vector2(273,25));
        arena.entryGate.SetActive(false);
        arena.exitGate=Gate("Arena Exit",new Vector2(305,25));
        boss.SetActive(false);
    }
    static GameObject Gate(string name,Vector2 pos)
    {
        var o=new GameObject(name);o.transform.SetParent(bossGroup,false);o.transform.position=pos;o.layer=groundLayer;
        o.AddComponent<BoxCollider2D>().size=new Vector2(.7f,8);
        SpriteObject("Gate",o.transform,brickSprite,Vector3.zero,new Vector2(.7f,8),new Color(.8f,.32f,.13f),4);
        return o;
    }

    static void BuildBackground(Transform parent,Tilemap wall)
    {
        var tileset=AssetDatabase.LoadAllAssetsAtPath(Root+"/Art/CaveWallTiles.asset").OfType<Tile>().ToArray();
        wall.color=new Color(.31f,.22f,.28f,.85f);
        for(int x=0;x<=310;x++)
        {
            int y=FloorAt(x);
            int top=x>249?36:x>184?y+8:x>110?15:14;
            for(int h=y-1;h<top;h++) if((x+h)%5!=0)
                wall.SetTile(new Vector3Int(x,h,0),tileset[Mathf.Abs(x*7+h*3)%tileset.Length]);
        }
        var background=Group("Background",parent);
        var path=Root+"/Art/Mountains.png";
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        for(int x=-20;x<360;x+=64)
        {
            var sr=SpriteObject("Distant mountains",background,sprite,new Vector3(x,10,5),
                new Vector2(64/sprite.bounds.size.x,80/sprite.bounds.size.y),new Color(.38f,.24f,.29f),-30);
            sr.flipX=(x/64)%2==0;
        }
    }

    static void Decorate()
    {
        var labelRoot=new GameObject("Map2Labels").transform;
        var titles=new[]{("ĐÈO TRO TÀN",new Vector2(10,7)),("CẦU NHAM NỨT",new Vector2(68,12)),("LÒ RÈN CỔ",new Vector2(137,13)),("ỐNG KHÓI NÚI LỬA",new Vector2(210,24)),("ĐỀN TRÁI TIM NÚI LỬA",new Vector2(282,33))};
        foreach(var title in titles)
        {
            var o=new GameObject(title.Item1,typeof(TextMeshPro));o.transform.SetParent(labelRoot);o.transform.position=title.Item2;
            var text=o.GetComponent<TextMeshPro>();text.text=title.Item1;text.fontSize=3.2f;text.color=new Color(1,.72f,.37f);
            text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(25,4);
        }
        // Basalt pillars and a large forge hearth are built from tiles, with generated lava inside.
        var map=GameObject.Find("Grid/ForegroundDetails").GetComponent<Tilemap>();
        for(int x=151;x<=161;x++) for(int y=-3;y<=6;y++)
            if(x==151||x==161||y==6) map.SetTile(new Vector3Int(x,y,0),T(1,1));
        for(int x=153;x<=159;x++) for(int y=-3;y<=0;y++) map.SetTile(new Vector3Int(x,y,0),lavaTile);
        var rock=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/Rock.png");
        for(int x=8;x<269;x+=17)
            SpriteObject("Rock",labelRoot,rock,new Vector3(x,FloorAt(x)+1.5f,0),Vector2.one,new Color(.8f,.65f,.6f),3);
    }

    static void GeneratePlaceholderArt()
    {
        Directory.CreateDirectory(Root+"/Art/Generated");
        lavaSprite=Generated("Lava_Placeholder",true);
        brickSprite=Generated("Basalt_Placeholder",false);
        var path=Root+"/Art/Generated/LavaTile.asset";
        lavaTile=AssetDatabase.LoadAssetAtPath<Tile>(path);
        if(!lavaTile) {lavaTile=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(lavaTile,path);}
        lavaTile.sprite=lavaSprite;lavaTile.colliderType=Tile.ColliderType.None;EditorUtility.SetDirty(lavaTile);
        File.WriteAllText(Root+"/Art/Generated/README.txt","Deterministic 32x32 placeholder lava and basalt created by Map2LevelBuilder. No external download. Replace with licensed production art if desired.");
    }

    static Sprite Generated(string name,bool lava)
    {
        string path=Root+"/Art/Generated/"+name+".png";
        if(!File.Exists(path))
        {
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);
            for(int y=0;y<32;y++) for(int x=0;x<32;x++)
            {
                int v=((x/3+y/4)*13+x*y)%11;
                Color c=lava?(v<3?new Color(1,.83f,.3f):v<7?new Color(.96f,.36f,.08f):new Color(.48f,.075f,.07f))
                    :(v<3?new Color(.34f,.29f,.38f):v<8?new Color(.22f,.18f,.27f):new Color(.13f,.1f,.17f));
                if(lava && y>28) c=new Color(1,.91f,.45f);
                texture.SetPixel(x,y,c);
            }
            texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.spritePixelsPerUnit=32;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    [MenuItem("Game DHN/Map 2/Validate")]
    public static void Validate()
    {
        groundLayer=LayerMask.NameToLayer("Ground");
        var scene=SceneManager.GetActiveScene();
        Require(scene.path==ScenePath,"Wrong scene");
        Require(Object.FindObjectsByType<Grid>(FindObjectsSortMode.None).Length==1,"Grid count");
        var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
        Require(all.Count(x=>x is CharacterManager)==1,"CharacterManager count");
        Require(all.Count(x=>x is GameManager)==1,"GameManager count");
        Require(all.Count(x=>x is Map2Checkpoint)>=3,"Checkpoint count");
        Require(all.Count(x=>x is MagmaSwitch)==2,"Switch count");
        Require(all.Count(x=>x is Map2BossArena)==1,"Boss arena count");
        var floor=GameObject.Find("Grid/Ground").GetComponent<Tilemap>();
        Require(floor.GetComponent<CompositeCollider2D>()!=null,"Ground collider missing");
        Require(floor.gameObject.layer==groundLayer,"Ground layer");
        foreach(var map in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            foreach(var p in map.cellBounds.allPositionsWithin)
                if(map.HasTile(p)) Require(map.GetSprite(p)!=null,"Missing sprite "+p);
        foreach(var h in all.OfType<LavaHazard>()) Require(h.GetComponent<Collider2D>().isTrigger && h.damageInterval>=.1f,"Hazard invalid");
        foreach(var e in all.OfType<EnemyAI>()) Require(e.groundLayer.value==(1<<groundLayer),"Enemy ground mask");
        foreach(var g in all.OfType<FireGeyser>()) Require(g.warning>=.7f && g.activeDuration>=1 && g.activeDuration<=1.5f,"Geyser timing");
        Require(GameObject.Find("Gameplay/Spawns/Spawn") && GameObject.Find("Gameplay/Spawns/Exit"),"Spawn/exit");
        Debug.Log("[Map2] EDITOR_VALIDATION_PASS");
    }

    public static void EnableBuildScene()
    {
        var scenes=EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s=>s.path==ScenePath);
        int index=scenes.FindIndex(s=>s.path=="Assets/Scenes/Nhan/MAP.unity");
        Require(index>=0,"MAP1 missing from Build Settings");
        scenes.Insert(index+1,new EditorBuildSettingsScene(ScenePath,true));
        EditorBuildSettings.scenes=scenes.ToArray();
    }
    static void Require(bool condition,string message) {if(!condition) throw new Exception("[Map2] "+message);}
}
