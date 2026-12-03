using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.CharacterSystem;
using Nhan;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkillTreeRemaster.Editor
{
    public static class SkillTreeRemasterInstaller
    {
        private const string ScenePath = "Assets/Scenes/Nhan/MAP.unity";
        private const string Base = "Assets/UI/SkillTreeRemaster";
        private static TMP_FontAsset font;
        private static readonly string[] ElementNames = { "BĂNG", "LỬA", "SÉT", "ĐỘC" };
        private static readonly string[] ElementIcons = { "Ice_Branch", "Fire_Branch", "Light_Branch", "Poison_Branch" };
        private static readonly SkillNodeId[][] ElementNodes = {
            new[]{SkillNodeId.Ice_T1,SkillNodeId.Ice_T2,SkillNodeId.Ice_T3,SkillNodeId.Ice_Ult},
            new[]{SkillNodeId.Fire_T1,SkillNodeId.Fire_T2,SkillNodeId.Fire_T3,SkillNodeId.Fire_Ult},
            new[]{SkillNodeId.Light_T1,SkillNodeId.Light_T2,SkillNodeId.Light_T3,SkillNodeId.Light_Ult},
            new[]{SkillNodeId.Poison_T1,SkillNodeId.Poison_T2,SkillNodeId.Poison_T3,SkillNodeId.Poison_Ult}
        };
        private static readonly SkillNodeId[] Combat = {
            SkillNodeId.Combat_Dmg1,SkillNodeId.Combat_Crit,SkillNodeId.Combat_Pierce,SkillNodeId.Combat_Aim,
            SkillNodeId.Combat_AtkSpeed,SkillNodeId.Combat_Lifesteal,SkillNodeId.Combat_Bloodlust,SkillNodeId.Combat_Ult
        };
        private static readonly SkillNodeId[] Survival = {
            SkillNodeId.Surv_HP1,SkillNodeId.Surv_Regen,SkillNodeId.Surv_Dodge,SkillNodeId.Surv_Armor,
            SkillNodeId.Surv_MoveSpeed,SkillNodeId.Surv_Resist,SkillNodeId.Surv_Shield,SkillNodeId.Surv_Ult
        };
        private static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out Color color); return color; }
        private static Sprite S(string key, bool icon = false)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(Base + "/" + (icon ? "Icons/" : "Sprites/") + key + ".png");
        }
        private static void SetupImporters()
        {
            foreach (var dir in new[] { Base + "/Icons", Base + "/Sprites" })
            {
                foreach (var p in Directory.GetFiles(dir, "*.png", SearchOption.TopDirectoryOnly))
                {
                    var path = p.Replace("\\", "/");
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;
                    bool panels = path.Contains("/Sprites/") && !path.Contains("SkillIcons_Atlas");
                    bool dirty = ti.textureType != TextureImporterType.Sprite
                        || ti.spriteImportMode != SpriteImportMode.Single
                        || ti.filterMode != FilterMode.Point
                        || ti.textureCompression != TextureImporterCompression.Uncompressed
                        || ti.mipmapEnabled
                        || (panels && ti.spriteBorder != new Vector4(12,12,12,12));
                    if (!dirty) continue;
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsPerUnit = 32f;
                    ti.filterMode = FilterMode.Point;
                    ti.mipmapEnabled = false;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.alphaIsTransparency = true;
                    ti.spriteBorder = panels ? new Vector4(12,12,12,12) : Vector4.zero;
                    ti.SaveAndReimport();
                }
            }
        }
        private static RectTransform R(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var tr = go.GetComponent<RectTransform>();
            tr.SetParent(parent, false);
            tr.anchorMin = tr.anchorMax = new Vector2(.5f,.5f);
            tr.pivot = new Vector2(.5f,.5f);
            tr.anchoredPosition = new Vector2(x,y);
            tr.sizeDelta = new Vector2(w,h);
            tr.localScale = Vector3.one;
            return tr;
        }
        private static Image Pic(string name, Transform parent, float x, float y, float w, float h, Sprite sprite, Color color, bool hit = false)
        {
            var tr = R(name,parent,x,y,w,h);
            var im = tr.gameObject.AddComponent<Image>();
            im.sprite = sprite;
            im.color = color;
            im.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            im.raycastTarget = hit;
            return im;
        }
        private static TextMeshProUGUI Label(string name, Transform parent, string value, float x, float y, float w, float h,
            float size = 20, string color="#52341F", TextAlignmentOptions alignment=TextAlignmentOptions.Center)
        {
            var tr = R(name,parent,x,y,w,h);
            var tmp = tr.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = value;
            tmp.color = C(color);
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = alignment;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = size * .72f;
            tmp.fontSizeMax = size;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            return tmp;
        }
        private static Button Button(string name, Transform parent, string txt, float x, float y, float w, float h, string bg,
            float fs = 24, string fg="#FFF2D5")
        {
            var img = Pic(name,parent,x,y,w,h,S(bg),Color.white,true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var c = btn.colors;
            c.normalColor = Color.white;
            c.highlightedColor = C("#FFF3C8");
            c.pressedColor = C("#D5C6A6");
            c.selectedColor = Color.white;
            btn.colors = c;
            Label("Label",img.transform,txt,0,0,w-22,h-12,fs,fg);
            return btn;
        }
        private static Image Icon(string name, Transform parent, string file, float x, float y, float s)
        {
            var im = Pic(name,parent,x,y,s,s,S(file,true),Color.white);
            im.preserveAspect = true;
            return im;
        }

        [MenuItem("Tools/Skill Tree/Apply inventory-style remaster")]
        public static void Install()
        {
            try
            {
                SetupImporters();
                var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                var tree = UnityEngine.Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                    .FirstOrDefault(x=>x.name=="SkillTreePanelNew");
                if (tree == null) throw new Exception("SkillTreePanelNew not found in MAP");
                if (tree.transform.Find("SkinRemaster_2026") != null)
                {
                    Debug.Log("[SkillTreeRemaster] Already installed. Skipping changes.");
                    return;
                }
                var oldNodes = tree.GetComponentsInChildren<SkillNodeUI>(true);
                if (oldNodes.Length != 32 || oldNodes.Select(n=>n.nodeId).Distinct().Count()!=32)
                    throw new Exception("Expected 32 unique skill nodes, found "+oldNodes.Length);
                var byId = oldNodes.ToDictionary(n=>n.nodeId,n=>n);
                font=tree.GetComponentsInChildren<TextMeshProUGUI>(true).Select(t=>t.font).FirstOrDefault(f=>f!=null);
                if (font == null) font=TMP_Settings.defaultFontAsset;
                if (font == null) throw new Exception("No TextMeshPro font found");

                var skin = R("SkinRemaster_2026",tree.transform,0,0,1700,920);
                Pic("Paper_and_Wood",skin,0,0,1690,914,S("Panel_Outer"),Color.white);
                var header = Pic("Header_Green",skin,0,407,1628,78,S("Tab_Green"),Color.white);
                Label("Title",header.transform,"CÂY KỸ NĂNG",-581,0,440,56,41,"#FFF1CB",TextAlignmentOptions.Left);
                var character = Label("Character_Name",header.transform,"32 KỸ NĂNG",-30,0,555,54,25,"#FFE7B6");
                Icon("KeyIcon",header.transform,"Elemental_Branch",548,0,53);
                var key = Label("Text_Keys",header.transform,"CHÌA KHÓA: 00",655,0,255,56,25,"#FFF1CB");
                var close = Button("Button_Close",skin,"X",780,402,70,67,"Button_Red",35);

                var tabs = new Button[3];
                var tabImgs = new Image[3];
                string[] tabLabels={"NGUYÊN TỐ","CHIẾN ĐẤU","SINH TỒN"};
                for (int i=0;i<3;i++)
                {
                    float x=-575+i*366;
                    tabs[i]=Button("Tab_"+i,skin,tabLabels[i],x,321,344,65,i==0?"Tab_Green":"Tab_Brown",27);
                    tabImgs[i]=tabs[i].GetComponent<Image>();
                }
                Label("KeyboardHint",skin,"Phím T: Mở / Đóng",590,322,410,46,20,"#64452F");

                var left = Pic("Left_Container",skin,-263,-18,1086,594,S("Panel_Inner"),Color.white);
                var heading = Label("BranchHeading",left.transform,"HỆ NGUYÊN TỐ",-343,253,350,49,32,"#52351F",TextAlignmentOptions.Left);
                Label("Guide",left.transform,"Chọn một kỹ năng để xem điều kiện mở khóa",265,253,535,42,18,"#98724F",TextAlignmentOptions.Right);

                var elemental = R("Page_Elemental",left.transform,0,-19,1056,506);
                var combat = R("Page_Combat",left.transform,0,-19,1056,506);
                var survival = R("Page_Survival",left.transform,0,-19,1056,506);
                var pages = new[]{ elemental.gameObject,combat.gameObject,survival.gameObject };
                foreach (var page in pages) page.SetActive(true);

                for(int row=0;row<4;row++)
                {
                    float y=176-row*121;
                    var emblem=Pic("Element_"+ElementNames[row],elemental,-448,y,146,98,S("Card_Normal"),Color.white);
                    Icon("ElementIcon",emblem.transform,ElementIcons[row],-43,8,61);
                    Label("ElementName",emblem.transform,ElementNames[row],31,12,94,34,23);
                    Label("ElementStatus",emblem.transform,"",31,-26,94,24,13,"#148568");
                    for(int tier=0;tier<4;tier++)
                    {
                        float x=-273+tier*221;
                        PrepareNode(byId[ElementNodes[row][tier]],elemental,x,y,185,98);
                        if(tier<3) Label("Arrow",elemental,">",x+109,y,30,42,31,"#548873");
                    }
                }

                LayoutGrid(byId,combat,Combat);
                LayoutGrid(byId,survival,Survival);

                var right=Pic("Detail_Container",skin,558,-18,490,594,S("Panel_Parchment"),Color.white);
                var detailHeader=Pic("Detail_Header",right.transform,0,251,452,57,S("Tab_Green"),Color.white);
                Label("Title",detailHeader.transform,"CHI TIẾT KỸ NĂNG",0,0,400,43,27,"#FFF4D4");
                var detailIcon=Icon("Preview_Icon",right.transform,"Ice_T1",-176,151,83);
                var detailTitle=Label("Text_SkillName",right.transform,"CHỌN KỸ NĂNG",46,165,312,69,28,"#52341F",TextAlignmentOptions.Left);
                var detailLevel=Label("Text_SkillLevel",right.transform,"Cấp độ: 0 / 1",35,106,320,35,19,"#76513B",TextAlignmentOptions.Left);
                Pic("Divider_1",right.transform,0,75,430,6,null,C("#AA7750"));
                var detailType=Label("Text_SkillType",right.transform,"Hệ / chỉ số kỹ năng",0,4,422,124,17,"#69482E",TextAlignmentOptions.TopLeft);
                Pic("Divider_2",right.transform,0,-68,430,5,null,C("#AA7750"));
                var detailCost=Label("Text_SkillCost",right.transform,"Điều kiện & chi phí",0,-93,422,44,19,"#76513B",TextAlignmentOptions.Left);
                Label("DescriptionLabel",right.transform,"MÔ TẢ KỸ NĂNG",-107,-139,210,30,21,"#613D25",TextAlignmentOptions.Left);
                var desc=Label("Text_SkillDesc",right.transform,"",0,-192,421,80,18,"#836247",TextAlignmentOptions.TopLeft);
                var upgrade=Button("Button_Upgrade",right.transform,"HỌC KỸ NĂNG",0,-263,424,59,"Button_Gold",26);
                var upgradeText=upgrade.GetComponentInChildren<TextMeshProUGUI>();

                var footer=Pic("Status_Footer",skin,0,-403,1629,70,S("Panel_Parchment"),Color.white);
                string[] statusNames={"Đã học","Có thể học","Chưa mở","Khóa hệ"};
                string[] statusColors={"#0B9D66","#E6A825","#A9A59F","#926B95"};
                float[] statusX={-690,-420,-139,114};
                for(int i=0;i<4;i++)
                {
                    Pic("Dot_"+i,footer.transform,statusX[i]-48,0,22,22,null,C(statusColors[i]));
                    Label("Legend_"+i,footer.transform,statusNames[i],statusX[i]+35,0,171,36,18,"#64422A");
                }
                var reset=Button("Btn_Reset",footer.transform,"ĐẶT LẠI ĐIỂM",613,0,330,52,"Tab_Brown",23);

                var presenter=tree.gameObject.AddComponent<SkillTreeRemasterPresenter>();
                presenter.skillTree=tree;
                presenter.tabs=tabs;
                presenter.tabBackgrounds=tabImgs;
                presenter.branchPages=pages;
                presenter.branchHeading=heading;
                presenter.keyLabel=key;
                presenter.characterLabel=character;
                presenter.nodes=oldNodes;
                presenter.detailIcon=detailIcon;

                tree.mainPanel=tree.gameObject;
                tree.keyCountText=key;
                tree.closeButton=close;
                tree.resetButton=reset;
                tree.activeCharacterNameText=character;
                tree.previewIconImage=detailIcon;
                tree.detailTitleText=detailTitle;
                tree.detailTypeText=detailType;
                tree.detailLevelText=detailLevel;
                tree.detailCostText=detailCost;
                tree.detailDescText=desc;
                tree.upgradeButton=upgrade;
                tree.upgradeButtonText=upgradeText;
                tree.nodeUIList=new List<SkillNodeUI>(oldNodes);

                foreach(Transform old in tree.transform)
                {
                    if(old!=skin) old.gameObject.SetActive(false);
                }
                pages[1].SetActive(false);
                pages[2].SetActive(false);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save MAP scene");
                AssetDatabase.SaveAssets();
                Debug.Log("[SkillTreeRemaster] SUCCESS: 32 existing skill nodes retained, UI rebuilt, no gameplay logic changed.");
                Debug.Log("[SkillTreeRemaster] Scene: "+ScenePath+" Icons: "+Directory.GetFiles(Base+"/Icons","*.png").Length);
            }
            catch(Exception e)
            {
                Debug.LogError("[SkillTreeRemaster] FAILED: "+e);
                throw;
            }
        }

        private static void LayoutGrid(Dictionary<SkillNodeId,SkillNodeUI> lookup, RectTransform parent, SkillNodeId[] ids)
        {
            Label("PageHint",parent,"Dùng chìa khóa để mở khóa kỹ năng theo điều kiện của từng nút",-10,222,990,45,19,"#805A3C");
            for(int i=0;i<ids.Length;i++)
            {
                int row=i/4,col=i%4;
                float x=-394+col*262;
                float y=95-row*195;
                PrepareNode(lookup[ids[i]],parent,x,y,223,142);
            }
        }

        private static void PrepareNode(SkillNodeUI node, RectTransform parent, float x, float y, float w, float h)
        {
            var rect=node.GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.pivot=new Vector2(.5f,.5f);
            rect.sizeDelta=new Vector2(w,h);
            rect.anchoredPosition=new Vector2(x,y);
            rect.localScale=Vector3.one;
            rect.localRotation=Quaternion.identity;
            node.gameObject.SetActive(true);
            for(int i=rect.childCount-1;i>=0;i--) rect.GetChild(i).gameObject.SetActive(false);

            var baseImage=node.GetComponent<Image>();
            if(baseImage==null)baseImage=node.gameObject.AddComponent<Image>();
            baseImage.sprite=S("Card_Normal");
            baseImage.type=Image.Type.Sliced;
            baseImage.raycastTarget=true;
            baseImage.color=Color.white;
            var button=node.GetComponent<Button>();
            if(button==null) button=node.gameObject.AddComponent<Button>();
            button.targetGraphic=baseImage;
            button.transition=Selectable.Transition.ColorTint;

            var highlight=Pic("Selected_Highlight",rect,0,0,w+6,h+6,S("Button_Gold"),C("#FFFFFF44"));
            highlight.transform.SetAsFirstSibling();
            highlight.gameObject.SetActive(false);
            var image=Icon("Icon_Skill",rect,node.nodeId.ToString(),-w*.31f,11,Mathf.Min(64,h*.62f));
            var def=SkillTreeDatabase.GetAllNodes().First(n=>n.id==node.nodeId);
            var name=Label("Text_Name",rect,SkillTreeRemasterPresenter.Pretty(node.nodeId,def.displayName),w*.13f,11,w*.54f,h*.53f,
                h>110?22:17,"#51331F",TextAlignmentOptions.Center);
            var badge=Pic("Status_Badge",rect,0,-h*.37f,w-11,h*.23f,S("Badge_Dark"),Color.white);
            var status=Label("Text_Status",badge.transform,"CHƯA MỞ",0,0,w-21,h*.22f,h>110?15:13,"#FFFFFF");
            var level=Label("Badge_Level",rect,"0/1",w*.35f,h*.36f,w*.24f,18,h>110?13:11,"#775941");

            node.iconImage=image;
            node.borderImage=baseImage;
            node.lockOverlayImage=null;
            node.lockIconGO=null;
            node.selectionHighlightImage=highlight;
            node.nameText=name;
            node.costText=status;
            node.levelText=level;
            node.overrideNameTextFormatting=false;
            node.useLockOverlay=false;
        }



        [MenuItem("Tools/Skill Tree/Sync remaster to SANH")]
        public static void SyncSanH()
        {
            const string sanhPath = "Assets/Scenes/Nhan/SANH.unity";
            var mapScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var source = mapScene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<SkillTreeUI>(true))
                .FirstOrDefault(ui => ui.name == "SkillTreePanelNew");
            if (source == null || source.GetComponent<SkillTreeRemasterPresenter>() == null)
                throw new Exception("Source remastered SkillTreePanelNew is missing from MAP");

            var destinationScene = EditorSceneManager.OpenScene(sanhPath, OpenSceneMode.Additive);
            var destinationUIs = destinationScene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<SkillTreeUI>(true)).ToArray();
            var existing = destinationUIs.FirstOrDefault(ui => ui.name == "SkillTreePanelNew");
            if (existing != null)
            {
                Debug.Log("[SkillTreeRemaster][SANH] Already installed; no changes.");
                return;
            }
            var legacy = destinationUIs.FirstOrDefault(ui => ui.name == "SkillTreePanel");
            if (legacy == null) throw new Exception("Original SkillTreePanel not found in SANH");

            var parent = legacy.transform.parent;
            var canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
            if (canvas == null) throw new Exception("Old skill tree has no parent Canvas in SANH; refusing install");

            var cloned = UnityEngine.Object.Instantiate(source.gameObject);
            cloned.name = "SkillTreePanelNew";
            SceneManager.MoveGameObjectToScene(cloned, destinationScene);
            cloned.transform.SetParent(parent, false);
            var r = cloned.GetComponent<RectTransform>();
            if (r != null)
            {
                r.anchoredPosition = Vector2.zero;
                r.localScale = Vector3.one;
                r.localRotation = Quaternion.identity;
            }
            cloned.SetActive(true);

            // Preserve all old objects and serialization; only disable the 15-node legacy UI
            // so that only the new 32-node panel handles the T shortcut.
            legacy.gameObject.SetActive(false);

            var newUI = cloned.GetComponent<SkillTreeUI>();
            var presenter = cloned.GetComponent<SkillTreeRemasterPresenter>();
            var nodes = cloned.GetComponentsInChildren<SkillNodeUI>(true);
            if (newUI == null || presenter == null || nodes.Length != 32
                || nodes.Select(n => n.nodeId).Distinct().Count() != 32
                || presenter.visualButtons == null || presenter.visualButtons.Length != 32)
            {
                UnityEngine.Object.DestroyImmediate(cloned);
                legacy.gameObject.SetActive(true);
                throw new Exception("SANH clone failed validation; original legacy UI restored");
            }

            EditorSceneManager.MarkSceneDirty(destinationScene);
            if (!EditorSceneManager.SaveScene(destinationScene))
                throw new Exception("Failed to save SANH remastered UI");
            Debug.Log("[SkillTreeRemaster][SANH] SUCCESS: legacy 15-node UI retained inactive, "
                + "new 32-node UI copied with 32 visible cards to " + sanhPath);
        }

        [MenuItem("Tools/Skill Tree/Validate both gameplay scenes")]
        public static void ValidateBothScenes()
        {
            foreach (var path in new[]{ ScenePath, "Assets/Scenes/Nhan/SANH.unity" })
            {
                var scene=EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var ui=scene.GetRootGameObjects()
                    .SelectMany(g => g.GetComponentsInChildren<SkillTreeUI>(true))
                    .FirstOrDefault(c => c.name == "SkillTreePanelNew");
                if (ui == null) throw new Exception(path + ": missing new UI");
                var presenter=ui.GetComponent<SkillTreeRemasterPresenter>();
                var nodes=ui.GetComponentsInChildren<SkillNodeUI>(true);
                if (presenter==null || presenter.visualButtons==null
                    || presenter.visualButtons.Length!=32 || presenter.tabs==null
                    || presenter.tabs.Length!=3 || presenter.branchPages==null
                    || presenter.branchPages.Length!=3
                    || nodes.Length!=32 || nodes.Select(n=>n.nodeId).Distinct().Count()!=32
                    || presenter.visualButtons.Any(b=>b==null)
                    || ui.resetButton==null || ui.upgradeButton==null || ui.closeButton==null
                    || ui.detailDescText==null || ui.previewIconImage==null
                    || ui.GetComponentInParent<Canvas>()==null)
                    throw new Exception(path+": failed scene UI validation");

                if (path.EndsWith("SANH.unity"))
                {
                    var legacy=scene.GetRootGameObjects()
                        .SelectMany(g=>g.GetComponentsInChildren<SkillTreeUI>(true))
                        .FirstOrDefault(c=>c.name=="SkillTreePanel");
                    if(legacy==null||legacy.gameObject.activeSelf)
                        throw new Exception(path+": legacy 15-node UI should be retained inactive");
                }
                Debug.Log("[SkillTreeRemaster][SCENE-CHECK] PASS: "+path+
                    " cards="+presenter.visualButtons.Length+" nodes="+nodes.Length);
            }
        }

        [MenuItem("Tools/Skill Tree/Rebuild persistent Vietnamese font")]
        public static void RebuildVietnameseFont()
        {
            var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var tree=UnityEngine.Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                .FirstOrDefault(x=>x.name=="SkillTreePanelNew");
            if(tree==null)throw new Exception("SkillTreePanelNew missing");
            var skin=tree.transform.Find("SkinRemaster_2026");
            if(skin==null)throw new Exception("Skin missing");
            var fontPath=Base+"/Vietnamese_Arial_Stable.asset";
            var newFont=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if(newFont==null)
            {
                var src=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Arial.ttf");
                if(src==null) throw new Exception("Font source missing");
                newFont=TMP_FontAsset.CreateFontAsset(src,72,6,
                    UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                    1024,1024,AtlasPopulationMode.Dynamic,true);
                if(newFont==null) throw new Exception("Failed to make font asset");
                AssetDatabase.CreateAsset(newFont,fontPath);
                var texture=newFont.atlasTexture;
                if(texture!=null && !AssetDatabase.Contains(texture))
                    AssetDatabase.AddObjectToAsset(texture,newFont);
                if(newFont.material!=null && !AssetDatabase.Contains(newFont.material))
                    AssetDatabase.AddObjectToAsset(newFont.material,newFont);
            }
            var labels=skin.GetComponentsInChildren<TextMeshProUGUI>(true);
            var chars=string.Concat(labels.Select(x=>x.text))+
                "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝĂĐĨŨƠƯàáâãèéêìíòóôõùúýăđĩũơư"+
                "ẠẢẤẦẨẪẬẮẰẲẴẶẸẺẼẾỀỂỄỆỈỊỌỎỐỒỔỖỘỚỜỞỠỢỤỦỨỪỬỮỰỲỴỶỸ"+
                "ạảấầẩẫậắằẳẵặẹẻẽếềểễệỉịọỏốồổỗộớờởỡợụủứừửữựỳỵỷỹ";
            bool added=newFont.TryAddCharacters(chars,out string missing);
            foreach(var label in labels)
            {
                label.font=newFont;
                label.fontSharedMaterial=newFont.material;
                label.ForceMeshUpdate(true);
            }
            var fontTex=newFont.atlasTexture;
            if(fontTex!=null && !AssetDatabase.Contains(fontTex))AssetDatabase.AddObjectToAsset(fontTex,newFont);
            if(newFont.material!=null && !AssetDatabase.Contains(newFont.material))
                AssetDatabase.AddObjectToAsset(newFont.material,newFont);
            EditorUtility.SetDirty(newFont);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save failed");
            AssetDatabase.SaveAssets();
            Debug.Log("[SkillTreeRemaster][FONT] charactersAdded="+added+" missing="+missing
                +" textures="+(newFont.atlasTextures==null?0:newFont.atlasTextures.Length)
                +" mainTexture="+(fontTex!=null)+" texSaved="+(fontTex!=null&&AssetDatabase.Contains(fontTex))
                +" labels="+labels.Length);
        }

        [MenuItem("Tools/Skill Tree/Repair node card rendering")]
        public static void RepairVisualCards()
        {
            var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var tree=UnityEngine.Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                .FirstOrDefault(x=>x.name=="SkillTreePanelNew");
            if(tree==null)throw new Exception("SkillTreePanelNew not found");
            var presenter=tree.GetComponent<SkillTreeRemasterPresenter>();
            if(presenter==null)throw new Exception("Presenter not found");
            font=tree.GetComponentsInChildren<TextMeshProUGUI>(true).Select(t=>t.font).FirstOrDefault(f=>f!=null);
            if(font==null)font=TMP_Settings.defaultFontAsset;
            var nodes=presenter.nodes;
            if(nodes==null||nodes.Length!=32)throw new Exception("Expected original 32 nodes");
            var visuals=new Button[32];
            for(int i=0;i<nodes.Length;i++)
            {
                var n=nodes[i];
                var rect=n.GetComponent<RectTransform>();
                var parent=rect.parent;
                var previous=parent.Find("Visual_"+n.nodeId);
                if(previous!=null)
                {
                    visuals[i]=previous.GetComponent<Button>();
                    continue;
                }
                var x=rect.anchoredPosition.x;
                var y=rect.anchoredPosition.y;
                var w=rect.sizeDelta.x;
                var h=rect.sizeDelta.y;
                var card=Pic("Visual_"+n.nodeId,parent,x,y,w,h,S("Card_Normal"),Color.white,true);
                card.gameObject.layer=5;
                var b=card.gameObject.AddComponent<Button>();
                b.targetGraphic=card;
                b.transition=Selectable.Transition.ColorTint;
                var c=b.colors;
                c.normalColor=Color.white;c.highlightedColor=C("#FFF0CA");
                c.pressedColor=C("#D5B77F");b.colors=c;
                var glow=Pic("Selected_Highlight",card.transform,0,0,w+5,h+5,S("Button_Gold"),C("#FFFFFF66"));
                glow.transform.SetAsFirstSibling();
                glow.gameObject.SetActive(false);
                var icon=Icon("Icon_Skill",card.transform,n.nodeId.ToString(),-w*.31f,11,Mathf.Min(64,h*.62f));
                var def=SkillTreeDatabase.GetAllNodes().First(k=>k.id==n.nodeId);
                var name=Label("Text_Name",card.transform,SkillTreeRemasterPresenter.Pretty(n.nodeId,def.displayName),
                    w*.13f,11,w*.54f,h*.53f,h>110?22:17,"#51331F",TextAlignmentOptions.Center);
                var bar=Pic("Status_Badge",card.transform,0,-h*.37f,w-11,h*.23f,S("Badge_Dark"),Color.white);
                var status=Label("Text_Status",bar.transform,"CHƯA MỞ",0,0,w-21,h*.22f,h>110?15:13,"#FFFFFF");
                var level=Label("Badge_Level",card.transform,"0/1",w*.35f,h*.36f,w*.24f,18,h>110?13:11,"#775941");
                n.borderImage=card;
                n.iconImage=icon;
                n.nameText=name;
                n.costText=status;
                n.levelText=level;
                n.selectionHighlightImage=glow;
                n.lockIconGO=null;
                n.lockOverlayImage=null;
                n.gameObject.SetActive(false);
                visuals[i]=b;
            }
            presenter.visualButtons=visuals;
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Saving failed");
            AssetDatabase.SaveAssets();
            Debug.Log("[SkillTreeRemaster][CARDS] repaired visible cards="+visuals.Count(x=>x!=null)
                +" original logic nodes="+nodes.Length);
        }

        [MenuItem("Tools/Skill Tree/Repair Vietnamese text and key icon")]
        public static void RepairPresentation()
        {
            var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var tree=UnityEngine.Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                .FirstOrDefault(x=>x.name=="SkillTreePanelNew");
            if(tree==null)throw new Exception("Cannot find the skill tree");
            var skin=tree.transform.Find("SkinRemaster_2026");
            if(skin==null)throw new Exception("The remastered UI has not been installed");
            var fontPath=Base+"/Vietnamese_Ariel_Dynamic.asset";
            var fontAsset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if(fontAsset==null)
            {
                var src=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Arial.ttf");
                if(src==null)throw new Exception("Arial.ttf not found inside Assets/Fonts");
                fontAsset=TMP_FontAsset.CreateFontAsset(src);
                if(fontAsset==null)throw new Exception("Cannot generate TMP font asset");
                var pop=typeof(TMP_FontAsset).GetProperty("atlasPopulationMode");
                if(pop!=null && pop.CanWrite)
                    pop.SetValue(fontAsset, Enum.Parse(pop.PropertyType,"Dynamic"));
                fontAsset.isMultiAtlasTexturesEnabled=true;
                AssetDatabase.CreateAsset(fontAsset,fontPath);
                if(fontAsset.material!=null && !AssetDatabase.Contains(fontAsset.material))
                    AssetDatabase.AddObjectToAsset(fontAsset.material,fontAsset);
            }
            int count=0;
            foreach(var text in skin.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                text.font=fontAsset;
                text.fontSharedMaterial=fontAsset.material;
                text.ForceMeshUpdate(true);
                count++;
            }
            var key=skin.Find("Header_Green/KeyIcon")?.GetComponent<Image>();
            if(key!=null)
            {
                var keySprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Nhan/key.png");
                if(keySprite!=null) key.sprite=keySprite;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed");
            AssetDatabase.SaveAssets();
            Debug.Log("[SkillTreeRemaster][REPAIR] font="+fontAsset.name+" labels="+count
                +" unicode="+fontAsset.HasCharacter('ỹ')+"/"+fontAsset.HasCharacter('ệ')+"/"+fontAsset.HasCharacter('ư')
                +" saved="+ScenePath);
        }

        [MenuItem("Tools/Skill Tree/Export visual preview")]
        public static void ExportPreview()
        {
            var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var original=UnityEngine.Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                .FirstOrDefault(x=>x.name=="SkillTreePanelNew");
            if(original==null)throw new Exception("SkillTree panel missing");
            const int W=1700, H=920;
            var cameraObj=new GameObject("Temp_EditorPreviewCamera");
            var cam=cameraObj.AddComponent<Camera>();
            cam.transform.position=new Vector3(0,0,-10);
            cam.transform.rotation=Quaternion.identity;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=C("#181C1C");
            cam.orthographic=true;
            cam.orthographicSize=5f;
            cam.cullingMask=1 << 5;
            cam.allowHDR=false;
            var rt=new RenderTexture(W,H,24,RenderTextureFormat.ARGB32);
            cam.targetTexture=rt;

            var canvasObj=new GameObject("Temp_SkillTreePreview",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasObj.layer=5;
            var canvas=canvasObj.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=cam;
            canvas.planeDistance=1f;
            canvas.pixelPerfect=true;
            var scaler=canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(W,H);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            var view=UnityEngine.Object.Instantiate(original.gameObject,canvasObj.transform,false);
            view.name="VisualPreviewOnly";
            var viewRect=view.GetComponent<RectTransform>();
            viewRect.anchoredPosition=Vector2.zero;
            viewRect.localScale=Vector3.one;
            view.SetActive(true);
            // Render the UI alone, without any gameplay scenery in the open scene.
            foreach (var tr in view.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer=5;
            var canvasGroup=view.GetComponent<CanvasGroup>();
            if(canvasGroup!=null)canvasGroup.alpha=1f;
            var copies=view.GetComponentsInChildren<SkillNodeUI>(true);
            foreach(var n in copies)
            {
                if(n.nameText !=null)
                {
                    var def=SkillTreeDatabase.GetAllNodes().First(k=>k.id==n.nodeId);
                    n.nameText.text=SkillTreeRemasterPresenter.Pretty(n.nodeId,def.displayName);
                }
                if(n.costText!=null)n.costText.text=n.nodeId==SkillNodeId.Ice_T1 ? "ĐÃ HỌC" :
                    n.nodeId==SkillNodeId.Ice_T2 ? "CÓ THỂ HỌC" :
                    n.nodeId.ToString().StartsWith("Ice_") ? "CHƯA MỞ" : "KHÓA HỆ";
            }
            var viewUI=view.GetComponent<SkillTreeUI>();
            if(viewUI!=null)
            {
                if(viewUI.keyCountText!=null)viewUI.keyCountText.text="CHÌA KHÓA: 05";
                if(viewUI.activeCharacterNameText!=null)viewUI.activeCharacterNameText.text="CUNG THỦ • 32 KỸ NĂNG";
                if(viewUI.detailTitleText!=null)viewUI.detailTitleText.text="MŨI TÊN BĂNG";
                if(viewUI.detailTypeText!=null)viewUI.detailTypeText.text="Nguyên tố  •  Cấp 2";
                if(viewUI.detailDescText!=null)viewUI.detailDescText.text="Hàn khí đóng cung, tăng sức mạnh đòn đánh và làm chậm kẻ địch.";
                if(viewUI.detailLevelText!=null)viewUI.detailLevelText.text="Cấp độ: 0 / 1";
                if(viewUI.detailCostText!=null)viewUI.detailCostText.text="Chi phí: 2 chìa khóa";
                if(viewUI.upgradeButtonText!=null)viewUI.upgradeButtonText.text="HỌC KỸ NĂNG";
            }
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev=RenderTexture.active;
            RenderTexture.active=rt;
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,false);
            tex.ReadPixels(new Rect(0,0,W,H),0,0);
            tex.Apply();
            var output=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "UnityCLI/Logs/SkillTreeRemaster_ActualUI_Preview.png");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllBytes(output,tex.EncodeToPNG());
            Debug.Log("[SkillTreeRemaster][PREVIEW] "+output+" bytes="+new FileInfo(output).Length);
            RenderTexture.active=prev;
            cam.targetTexture=null;
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(canvasObj);
            UnityEngine.Object.DestroyImmediate(cameraObj);
        }

        [MenuItem("Tools/Skill Tree/Validate remaster")]
        public static void Validate()
        {
            var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var tree=UnityEngine.Object.FindObjectsByType<SkillTreeUI>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                .FirstOrDefault(x=>x.name=="SkillTreePanelNew");
            if(tree==null)throw new Exception("SkillTreeUI missing");
            var nodes=tree.GetComponentsInChildren<SkillNodeUI>(true);
            bool valid=tree.transform.Find("SkinRemaster_2026")!=null
                && nodes.Length==32 && nodes.Select(n=>n.nodeId).Distinct().Count()==32
                && tree.resetButton!=null && tree.upgradeButton!=null && tree.closeButton!=null
                && tree.detailDescText!=null && tree.previewIconImage!=null
                && nodes.All(n=>n.iconImage!=null&&n.iconImage.sprite!=null&&n.nameText!=null&&n.costText!=null);
            var p=tree.GetComponent<SkillTreeRemasterPresenter>();
            bool cardsValid = p != null && p.visualButtons != null && p.visualButtons.Length == 32
                && p.visualButtons.All(b => b != null && b.gameObject.activeSelf && b.GetComponent<Image>()?.sprite != null)
                && p.tabs != null && p.tabs.Length == 3
                && p.branchPages != null && p.branchPages.Length == 3
                && p.nodes != null && p.nodes.Length == 32;
            valid = valid && cardsValid;
            foreach (var n in nodes.Take(8))
            {
                var tr=n.GetComponent<RectTransform>();
                var im=n.GetComponent<Image>();
                var cg=n.GetComponent<CanvasGroup>();
                Debug.Log("[NODE-DEBUG] "+n.nodeId+" name="+n.name+" parent="+n.transform.parent.name
                    +" active="+n.gameObject.activeSelf+"/"+n.gameObject.activeInHierarchy
                    +" pos="+tr.anchoredPosition+" size="+tr.sizeDelta+" scale="+tr.localScale
                    +" image="+(im!=null && im.enabled)+" icon="+(n.iconImage!=null && n.iconImage.enabled)
                    +" cg="+(cg!=null?cg.alpha.ToString():"none")
                    +" nodeLayer="+n.gameObject.layer+" iconLayer="+(n.iconImage!=null?n.iconImage.gameObject.layer:-1));
            }
            Debug.Log("[SkillTreeRemaster][VALIDATE] nodes="+nodes.Length
                +" unique="+nodes.Select(n=>n.nodeId).Distinct().Count()
                +" presenters="+tree.GetComponents<SkillTreeRemasterPresenter>().Length
                +" result="+(valid?"PASS":"FAIL"));
            if(!valid)throw new Exception("Skill tree remaster validation failed");
        }
    }
}
