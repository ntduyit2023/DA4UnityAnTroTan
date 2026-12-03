#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

namespace Nhan
{
    [InitializeOnLoad]
    public class SwordsmanPrefabFixer
    {
        static SwordsmanPrefabFixer()
        {
            EditorApplication.delayCall += FixSwordsmanPrefabs;
        }

        public static void FixSwordsmanPrefabs()
        {
            string[] prefabPaths = new string[]
            {
                "Assets/Prefabs/Final/Swordsman_Attack1_FX.prefab",
                "Assets/Prefabs/Final/Swordsman_Special1_FX.prefab",
                "Assets/Prefabs/Final/Swordsman_Special2_FX.prefab"
            };

            int fixedCount = 0;

            foreach (string path in prefabPaths)
            {
                if (!File.Exists(path)) continue;

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    // Tạo instance tạm thời để chỉnh sửa
                    GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                    if (instance != null)
                    {
                        PlayerMagicOrb magicOrb = instance.GetComponent<PlayerMagicOrb>();
                        if (magicOrb != null)
                        {
                            bool changed = false;

                            if (magicOrb.rotateToVelocity)
                            {
                                magicOrb.rotateToVelocity = false;
                                changed = true;
                            }

                            if (magicOrb.spawnHitEffect)
                            {
                                magicOrb.spawnHitEffect = false;
                                changed = true;
                            }

                            if (changed)
                            {
                                PrefabUtility.SaveAsPrefabAsset(instance, path);
                                fixedCount++;
                                Debug.Log($"[SwordsmanPrefabFixer] Successfully auto-fixed components on: {path} (disabled arrow rotation and magic hit particles)");
                            }
                        }
                        Object.DestroyImmediate(instance);
                    }
                }
            }

            if (fixedCount > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }
    }
}
#endif
