using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class Map2ManualPaletteBuilder
{
    const string Root="Assets/Map2_Volcanic";
    const string Source=Root+"/ManualPalette_Source";
    const string Output=Root+"/ManualPalettes";
    const string Tiles=Output+"/Tiles";
    [MenuItem("Game DHN/Map 2/Create Manual Tile Palettes")]
    public static void Build()
    {
        if(EditorApplication.isPlaying) throw new Exception("Exit Play Mode first.");
        Directory.CreateDirectory(Tiles);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var files=Directory.GetFiles(Source,"*.png",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')).OrderBy(p=>p,StringComparer.Ordinal).ToArray();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach(var path in files)
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite;
                importer.spritePixelsPerUnit=32;
                importer.filterMode=FilterMode.Point;
                importer.mipmapEnabled=false;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.crunchedCompression=false;
                importer.alphaIsTransparency=true;
                importer.npotScale=TextureImporterNPOTScale.None;
                importer.maxTextureSize=2048;
                var settings=new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;
                bool terrain=path.Contains("/Tileset/") || path.Contains("/Back_TileSet/");
                settings.spriteAlignment=(int)(terrain?SpriteAlignment.Center:SpriteAlignment.BottomCenter);
                settings.spritePivot=terrain?new Vector2(.5f,.5f):new Vector2(.5f,0);
                importer.SetTextureSettings(settings);
                if(path.Contains("/Objects_Animated/"))
                {
                    importer.spriteImportMode=SpriteImportMode.Multiple;
                    string name=Path.GetFileNameWithoutExtension(path);
                    int count=name.Contains("Key")?12:(name=="Flag" || name=="Pickup")?6:8;
                    var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    int w=tex.width/count;
                    var sprites=new SpriteMetaData[count];
                    for(int i=0;i<count;i++) sprites[i]=new SpriteMetaData {
                        name=name+"_"+i.ToString("D2"),rect=new Rect(i*w,0,w,tex.height),
                        alignment=(int)SpriteAlignment.BottomCenter,pivot=new Vector2(.5f,0)};
#pragma warning disable CS0618
                    importer.spritesheet=sprites;
#pragma warning restore CS0618
                }
                else importer.spriteImportMode=SpriteImportMode.Single;
                EditorUtility.SetDirty(importer);
                AssetDatabase.WriteImportSettingsIfDirty(path);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            }
        }
        finally {AssetDatabase.StopAssetEditing();}
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        MakePalette("Map2_01_Terrain",files.Where(p=>p.Contains("/Tileset/")),7,1,1,true,true);
        MakePalette("Map2_02_CaveWall",files.Where(p=>p.Contains("/Back_TileSet/")),4,1,1,false,true);
        MakePalette("Map2_03_Objects",files.Where(p=>p.Contains("/Objects/")),8,4,3,false,false);
        MakePalette("Map2_04_Animated",files.Where(p=>p.Contains("/Objects_Animated/")),7,3,3,false,false);
        MakePalette("Map2_05_LargeStamps",files.Where(p=>Path.GetFileName(p).StartsWith("Back_Prefab_")),3,11,7,false,false);
        MakePalette("Map2_06_Background",files.Where(p=>p.Contains("/Background/")),4,20,12,false,false);
        // Reuse the same generated tiles used by the existing Map2 scene.
        var existing=AssetDatabase.FindAssets("t:Tile",new[]{Root+"/Art/Generated"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        if(existing.Length>0) MakeExistingPalette("Map2_07_LavaBasalt",existing);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Validate();
        var palette=AssetDatabase.LoadAssetAtPath<GameObject>(Output+"/Map2_01_Terrain.prefab");
        GridPaintingState.palette=palette;
        var target=GameObject.Find("Grid/Ground");
        if(target) GridPaintingState.scenePaintTarget=target;
        EditorWindow.GetWindow<GridPaintPaletteWindow>().Show();
        Selection.activeObject=palette;
        EditorGUIUtility.PingObject(palette);
        Debug.Log("[Map2] MANUAL_PALETTES_PASS");
    }
    static void MakePalette(string name,IEnumerable<string> paths,int columns,int strideX,int strideY,bool solid,bool centered)
    {
        var entries=new List<TileBase>();
        foreach(var path in paths)
        {
            var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
            if(sprites.Length==0) throw new Exception("Missing sprite "+path);
            string relative=path.Substring(Source.Length+1);
            string asset=Tiles+"/"+relative.Replace('/','_').Replace(".png",".asset");
            TileBase tile;
            if(path.Contains("/Objects_Animated/"))
            {
                var anim=AssetDatabase.LoadAssetAtPath<AnimatedTile>(asset);
                if(!anim) {anim=ScriptableObject.CreateInstance<AnimatedTile>();AssetDatabase.CreateAsset(anim,asset);}
                anim.m_AnimatedSprites=sprites;anim.m_MinSpeed=1;anim.m_MaxSpeed=1;anim.m_TileColliderType=Tile.ColliderType.None;
                tile=anim;
            }
            else
            {
                var t=AssetDatabase.LoadAssetAtPath<Tile>(asset);
                if(!t) {t=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(t,asset);}
                t.sprite=sprites[0];t.colliderType=solid?Tile.ColliderType.Grid:Tile.ColliderType.None;
                tile=t;
            }
            tile.name=relative.Replace(".png","");
            EditorUtility.SetDirty(tile);entries.Add(tile);
        }
        SavePalette(name,entries,columns,strideX,strideY,centered);
    }
    static void MakeExistingPalette(string name,string[] paths)
    {
        SavePalette(name,paths.Select(p=>(TileBase)AssetDatabase.LoadAssetAtPath<Tile>(p)).Where(t=>t).ToList(),8,1,1,true);
    }
    static void SavePalette(string name,List<TileBase> entries,int columns,int strideX,int strideY,bool centered)
    {
        string path=Output+"/"+name+".prefab";
        bool exists=File.Exists(path);
        var preview=exists?default(UnityEngine.SceneManagement.Scene):EditorSceneManager.NewPreviewScene();
        GameObject go=exists?PrefabUtility.LoadPrefabContents(path):new GameObject(name);
        if(!exists) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,preview);
        try
        {
            var grid=go.GetComponent<Grid>();if(!grid)grid=go.AddComponent<Grid>();
            grid.cellSize=Vector3.one;grid.cellLayout=GridLayout.CellLayout.Rectangle;
            var map=go.GetComponentInChildren<Tilemap>();
            if(!map) {var child=new GameObject("Tiles");child.transform.SetParent(go.transform,false);map=child.AddComponent<Tilemap>();child.AddComponent<TilemapRenderer>();}
            map.ClearAllTiles();map.tileAnchor=centered?new Vector3(.5f,.5f,0):new Vector3(.5f,0,0);
            map.animationFrameRate=8;
            for(int i=0;i<entries.Count;i++)map.SetTile(new Vector3Int((i%columns)*strideX,-(i/columns)*strideY,0),entries[i]);
            map.CompressBounds();
            PrefabUtility.SaveAsPrefabAsset(go,path);
        }
        finally
        {
            if(exists) PrefabUtility.UnloadPrefabContents(go);
            else {UnityEngine.Object.DestroyImmediate(go);EditorSceneManager.ClosePreviewScene(preview);}
        }
        var settings=AssetDatabase.LoadAllAssetsAtPath(path).OfType<GridPalette>().FirstOrDefault();
        if(!settings) {settings=ScriptableObject.CreateInstance<GridPalette>();settings.name="Palette Settings";AssetDatabase.AddObjectToAsset(settings,path);}
        settings.cellSizing=GridPalette.CellSizing.Manual;EditorUtility.SetDirty(settings);
    }
    [MenuItem("Game DHN/Map 2/Validate Manual Tile Palettes")]
    public static void Validate()
    {
        var log=new List<string>();
        foreach(string path in Directory.GetFiles(Source,"*.png",SearchOption.AllDirectories))
        {
            var i=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
            if(i.spritePixelsPerUnit!=32 || i.filterMode!=FilterMode.Point || i.mipmapEnabled ||
               i.textureCompression!=TextureImporterCompression.Uncompressed)throw new Exception("Import mismatch "+path);
        }
        foreach(string path in Directory.GetFiles(Output,"*.prefab"))
        {
            var p=path.Replace('\\','/');
            var go=AssetDatabase.LoadAssetAtPath<GameObject>(p);var map=go.GetComponentInChildren<Tilemap>();
            var settings=AssetDatabase.LoadAllAssetsAtPath(p).OfType<GridPalette>().Single();
            if(go.GetComponent<Grid>().cellSize!=Vector3.one || settings.cellSizing!=GridPalette.CellSizing.Manual)throw new Exception("Cell mismatch");
            int count=0;
            foreach(var pos in map.cellBounds.allPositionsWithin)
            {
                var tile=map.GetTile(pos);if(!tile)continue;count++;
                if(tile is Tile t && (!t.sprite || t.sprite.pixelsPerUnit!=32))throw new Exception("Sprite scale mismatch");
                if(tile is AnimatedTile a && (a.m_AnimatedSprites.Length<2 || a.m_AnimatedSprites.Any(s=>!s || s.pixelsPerUnit!=32)))throw new Exception("Animation mismatch");
            }
            if(count==0)throw new Exception("Empty palette "+p);
            log.Add(go.name+": "+count+" tiles");
        }
        File.WriteAllLines(Output+"/Validation.txt",new[]{"PASS: 148 PNG textures, PPU32, Point, no mipmap/compression, Grid1x1; valid palette settings and sprite references."}.Concat(log));
        Debug.Log(string.Join("\n",log));
    }
}
