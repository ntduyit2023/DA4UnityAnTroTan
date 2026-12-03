#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

namespace Nhan
{
    [InitializeOnLoad]
    public class ArcherPrefabFixer
    {
        static ArcherPrefabFixer()
        {
            EditorApplication.delayCall += FixArcherPrefabs;
        }

        public static void FixArcherPrefabs()
        {
            // 1. Fix NormalArrow
            FixPrefab("Assets/Prefabs/Final/NormalArrow.prefab", false, Color.gray);

            // 2. Fix PoisonArrow
            FixPrefab("Assets/Prefabs/Final/PoisonArrow.prefab", true, new Color(0.2f, 0.9f, 0.2f, 1f)); // Màu xanh lá độc

            // 3. Fix MagicArrow
            FixPrefab("Assets/Prefabs/Final/MagicArrow.prefab", true, Color.cyan);
        }

        private static void FixPrefab(string path, bool spawnHitEffect, Color hitEffectColor)
        {
            if (!File.Exists(path)) return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (instance != null)
                {
                    PlayerMagicOrb magicOrb = instance.GetComponent<PlayerMagicOrb>();
                    if (magicOrb != null)
                    {
                        bool changed = false;

                        if (magicOrb.spawnHitEffect != spawnHitEffect)
                        {
                            magicOrb.spawnHitEffect = spawnHitEffect;
                            changed = true;
                        }

                        if (magicOrb.hitEffectColor != hitEffectColor)
                        {
                            magicOrb.hitEffectColor = hitEffectColor;
                            changed = true;
                        }

                        if (changed)
                        {
                            PrefabUtility.SaveAsPrefabAsset(instance, path);
                            Debug.Log($"[ArcherPrefabFixer] Fixed hit effects on: {path} (spawnHitEffect={spawnHitEffect}, color={hitEffectColor})");
                        }
                    }
                    Object.DestroyImmediate(instance);
                }
            }
        }
    }
}
#endif
