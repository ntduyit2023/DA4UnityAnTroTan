using System;
using System.Linq;
using System.Reflection;
using Nhan;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkillTreeRemaster.Editor
{
    /// <summary>
    /// Editor-only UI interaction smoke: no save data, key spending, skill reset,
    /// gameplay simulation or scene asset modifications.
    /// </summary>
    public static class SkillTreeRemasterSmokeTests
    {
        private static readonly BindingFlags PrivateInstance =
            BindingFlags.NonPublic | BindingFlags.Instance;

        [MenuItem("Tools/Skill Tree/Run all safe validations")]
        public static void RunAll()
        {
            SkillTreeRemasterInstaller.ValidateBothScenes();
            Run();
            Debug.Log("[SkillTreeRemaster][FINAL-QA] PASS both scenes and 10 safe interaction checks");
        }

        [MenuItem("Tools/Skill Tree/Smoke test interactions (non-destructive)")]
        public static void Run()
        {
            int passed=0;
            foreach (string path in new[]{
                "Assets/Scenes/Nhan/MAP.unity",
                "Assets/Scenes/Nhan/SANH.unity"
            })
            {
                Scene scene=EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                SkillTreeUI source=scene.GetRootGameObjects()
                    .SelectMany(root=>root.GetComponentsInChildren<SkillTreeUI>(true))
                    .FirstOrDefault(component=>component.gameObject.name=="SkillTreePanelNew");
                if (source==null)throw new Exception(path+": missing new UI");
                GameObject clone=null;
                try
                {
                    clone=UnityEngine.Object.Instantiate(source.gameObject);
                    clone.name="TempUIInteractionTest";
                    clone.SetActive(true);
                    var ui=clone.GetComponent<SkillTreeUI>();
                    var presenter=clone.GetComponent<SkillTreeRemasterPresenter>();
                    Require(ui!=null&&presenter!=null,path+" missing component on clone");
                    var awakeUI=typeof(SkillTreeUI).GetMethod("Awake", PrivateInstance);
                    var awakePresenter=typeof(SkillTreeRemasterPresenter).GetMethod("Awake", PrivateInstance);
                    Require(awakeUI!=null&&awakePresenter!=null,"Missing UI startup methods");
                    awakeUI.Invoke(ui,null);
                    awakePresenter.Invoke(presenter,null);
                    var selectedField=typeof(SkillTreeUI).GetField("_currentlySelectedNode",PrivateInstance);
                    Require(selectedField!=null,"Missing selected node field");

                    // Tab state / navigation
                    presenter.tabs[0].onClick.Invoke();
                    CheckTab(presenter,0,path);
                    passed++;

                    var idx=Array.FindIndex(presenter.nodes, n=>n!=null&&n.nodeId==SkillNodeId.Ice_T2);
                    Require(idx>=0&&presenter.visualButtons[idx]!=null,path+": Ice_T2 card missing");
                    presenter.visualButtons[idx].onClick.Invoke();
                    var selected=(SkillNodeUI)selectedField.GetValue(ui);
                    Require(selected!=null&&selected.nodeId==SkillNodeId.Ice_T2,path+": ice card did not select logic node");
                    Require(selected.selectionHighlightImage!=null&&selected.selectionHighlightImage.gameObject.activeSelf,
                        path+": selected ice border not active");
                    passed++;

                    presenter.tabs[1].onClick.Invoke();
                    CheckTab(presenter,1,path);
                    selected=(SkillNodeUI)selectedField.GetValue(ui);
                    Require(selected!=null&&selected.nodeId>=SkillNodeId.Combat_Dmg1
                        && selected.nodeId<=SkillNodeId.Combat_Ult,path+": combat did not select combat node");
                    passed++;

                    presenter.tabs[2].onClick.Invoke();
                    CheckTab(presenter,2,path);
                    selected=(SkillNodeUI)selectedField.GetValue(ui);
                    Require(selected!=null&&selected.nodeId>=SkillNodeId.Surv_HP1
                        && selected.nodeId<=SkillNodeId.Surv_Ult,path+": survival did not select survival node");
                    passed++;

                    Require(ui.upgradeButton!=null&&ui.resetButton!=null&&ui.closeButton!=null,
                        path+": required button missing");
                    Require(ui.upgradeButton.GetComponent<Image>()!=null&&
                        ui.resetButton.GetComponent<Image>()!=null, path+": button sprite missing");
                    // Check close wiring safely, without invoking upgrade/reset (those alter save state).
                    ui.closeButton.onClick.Invoke();
                    var group=ui.GetComponent<CanvasGroup>();
                    Require(group!=null&&group.alpha<.01f&&!group.interactable&&!group.blocksRaycasts,
                        path+": Close button not wired to hide panel");
                    passed++;
                    Debug.Log("[SkillTreeRemaster][INTERACTION-SMOKE] PASS "+path+
                        " tab_0/1/2, card-to-original-ID, selection highlight, close");
                }
                finally
                {
                    if(clone!=null)UnityEngine.Object.DestroyImmediate(clone);
                }
            }
            Debug.Log("[SkillTreeRemaster][INTERACTION-SMOKE] TOTAL_PASS="+passed+
                " of 10 checks across 2 scenes; skill spend and reset intentionally not invoked");
        }

        private static void CheckTab(SkillTreeRemasterPresenter ui,int active,string path)
        {
            for(int i=0;i<3;i++)
                Require(ui.branchPages[i].activeSelf==(i==active),
                    path+": incorrect page visibility "+i+"/"+active);
        }
        private static void Require(bool ok,string message)
        {
            if(!ok)throw new Exception("[SkillTreeRemaster][INTERACTION-SMOKE] FAIL: "+message);
        }
    }
}
