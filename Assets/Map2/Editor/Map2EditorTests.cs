using System;
using System.IO;
using System.Linq;
using InfernalDepths;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class Map2EditorTests
{
    public static string LogDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UnityCLI", "Logs");
    static Map2EditorTests()
    {
        EditorApplication.playModeStateChanged+=OnPlayState;
    }

    [MenuItem("Game DHN/Map 2/Run Editor Tests")]
    public static void Run()
    {
        Map2LevelBuilder.Validate();
        var before=Counts();
        Map2LevelBuilder.Build();
        var once=Counts();
        Map2LevelBuilder.Build();
        var twice=Counts();
        if(once!=twice) throw new Exception("Builder duplicates or unstable object counts");
        var ground=GameObject.Find("Grid/Ground").GetComponent<Tilemap>();
        var ledges=GameObject.Find("Grid/One-Way Platforms").GetComponent<Tilemap>();
        if(!ledges.GetComponent<CompositeCollider2D>().usedByEffector) throw new Exception("One-way collider missing");
        var chars=UnityEngine.Object.FindFirstObjectByType<Game.CharacterSystem.CharacterManager>();
        foreach(var slot in chars.characterSlots)
        {
            if(!slot.characterGameObject.GetComponent<Nhan.PlayerController>() ||
               !slot.characterGameObject.GetComponent<Nhan.PlayerHealth>())
                throw new Exception("Character component missing");
        }
        var boss=UnityEngine.Object.FindFirstObjectByType<BossCombat>(FindObjectsInactive.Include);
        if(!boss || !boss.fireballPrefab || !boss.firePoint) throw new Exception("Boss refs incomplete");
        Map2LevelBuilder.EnableBuildScene();
        int map1=Array.FindIndex(EditorBuildSettings.scenes,s=>s.path=="Assets/Scenes/Nhan/MAP.unity");
        if(EditorBuildSettings.scenes[map1+1].path!=Map2LevelBuilder.ScenePath) throw new Exception("NextLevel order");
        VerifyRoute(ground,ledges);
        Directory.CreateDirectory(LogDirectory);
        File.WriteAllText(Path.Combine(LogDirectory,"Map2_EditorTests.txt"),"PASS\nBefore "+before+"\nFirst "+once+"\nRerun "+twice+"\nSingle Grid; tile/sprite references; collision; 4 checkpoints; 2 switches; enemy masks; boss references; MAP1 -> MAP2 build order.");
        Debug.Log("[Map2] EDITOR_TESTS_PASS "+twice);
    }

    static void VerifyRoute(Tilemap ground,Tilemap oneWay)
    {
        int previousX=5;
        float previousTop=FindSurface(ground,oneWay,5);
        for(int x=6;x<=307;x++)
        {
            if((x>=32&&x<=34)||(x>=83&&x<=85)||(x>=219&&x<=221)||(x>=120&&x<=122)) continue;
            float top=FindSurface(ground,oneWay,x);
            if(top<-20) throw new Exception("Route floor missing at "+x);
            float rise=top-previousTop;
            if(rise>2.01f || x-previousX-1>3) throw new Exception("Route step/gap outside limits at "+x);
            if(rise>0 || x-previousX>1)
            {
                float gravity=9.81f*3;
                float discriminant=12*12-2*gravity*Mathf.Max(0,rise);
                if(discriminant<0) throw new Exception("Jump too high");
                float flight=(12+Mathf.Sqrt(discriminant))/gravity;
                if(x-previousX>8*flight-.15f) throw new Exception("Jump too wide");
            }
            for(int h=1;h<=3;h++)
                if(ground.HasTile(new Vector3Int(x,Mathf.FloorToInt(top)+h-1,0)))
                    throw new Exception("Route headroom blocked at "+x);
            previousX=x;previousTop=top;
        }
    }

    static float FindSurface(Tilemap ground,Tilemap oneWay,int x)
    {
        int expected=x<50?(x<28?0:1):x<110?-6:x<185?-4:x<250?-2+2*((x-185)/6):20;
        if(x>=44&&x<56) expected=1-(x-44)/2;
        foreach(int y in new[]{expected,expected+1,expected-1})
            if(ground.HasTile(new Vector3Int(x,y,0))||oneWay.HasTile(new Vector3Int(x,y,0))) return y+1;
        return -999;
    }

    static string Counts()
    {
        var roots=SceneManager.GetActiveScene().GetRootGameObjects();
        var all=roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var maps=all.Select(t=>t.GetComponent<Tilemap>()).Where(t=>t).ToArray();
        return all.Length+" objects; "+string.Join(",",maps.Select(m=>m.name+":"+m.GetUsedTilesCount()).OrderBy(s=>s));
    }

    [MenuItem("Game DHN/Map 2/Capture Overview And Regions")]
    public static void Capture()
    {
        Directory.CreateDirectory(Map2LevelBuilder.Root+"/Previews");
        var go=new GameObject("Temporary Map2 Capture");
        var camera=go.AddComponent<Camera>();camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.1f,.065f,.12f);
        camera.nearClipPlane=.1f;camera.farClipPlane=100;
        try
        {
            Shot(camera,"00_Overview",new Vector2(154,11),47,2560,768);
            Shot(camera,"01_AshPass",new Vector2(28,4),9,1280,720);
            Shot(camera,"02_AncientForge",new Vector2(147,4),15,1280,720);
            Shot(camera,"03_VolcanicTemple",new Vector2(281,27),11,1280,720);
        }
        finally {UnityEngine.Object.DestroyImmediate(go);}
        AssetDatabase.Refresh();
    }

    static void Shot(Camera camera,string name,Vector2 center,float size,int w,int h)
    {
        var rt=new RenderTexture(w,h,24);
        var previous=RenderTexture.active;
        Texture2D texture=null;
        try
        {
            camera.transform.position=new Vector3(center.x,center.y,-20);
            camera.orthographicSize=size;camera.targetTexture=rt;camera.Render();
            RenderTexture.active=rt;
            texture=new Texture2D(w,h,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(0,0,w,h),0,0);texture.Apply();
            File.WriteAllBytes(Map2LevelBuilder.Root+"/Previews/"+name+".png",texture.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture=null;RenderTexture.active=previous;
            rt.Release();UnityEngine.Object.DestroyImmediate(rt);
            if(texture) UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [MenuItem("Game DHN/Map 2/Run Play Mode Tests")]
    public static void StartPlayTests()
    {
        if(EditorApplication.isPlaying) throw new Exception("Already playing");
        EditorSceneManager.OpenScene(Map2LevelBuilder.ScenePath);
        Directory.CreateDirectory(LogDirectory);
        SessionState.SetBool("InfernalDepths.RunProbe",true);
        EditorApplication.isPlaying=true;
    }

    static void OnPlayState(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("InfernalDepths.RunProbe",false))
        {
            InfernalDepths.Map2Session.Testing=true;
            new GameObject("Map2 Play Mode Test Probe").AddComponent<InfernalDepths.Map2SmokeProbe>();
        }
        if(state==PlayModeStateChange.ExitingPlayMode)
            SessionState.SetBool("InfernalDepths.RunProbe",false);
    }
}
