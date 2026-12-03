#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

namespace Nhan
{
    [InitializeOnLoad]
    public class SwordsmanSpriteFixer
    {
        static SwordsmanSpriteFixer()
        {
            EditorApplication.delayCall += FixSprites;
        }

        public static void FixSprites()
        {
            string folderPath = "Assets/Sprites/Nhan/SwordsMan";
            if (!Directory.Exists(folderPath))
            {
                Debug.LogWarning($"[SwordsmanSpriteFixer] Folder not found: {folderPath}");
                return;
            }

            string[] files = Directory.GetFiles(folderPath, "*.png");
            int fixedCount = 0;

            foreach (string file in files)
            {
                string relativePath = file.Replace("\\", "/");
                TextureImporter importer = AssetImporter.GetAtPath(relativePath) as TextureImporter;
                if (importer != null)
                {
                    bool fileChanged = false;
                    
                    if (importer.spritePixelsPerUnit != 32)
                    {
                        importer.spritePixelsPerUnit = 32;
                        fileChanged = true;
                    }
                    
                    if (importer.filterMode != FilterMode.Point)
                    {
                        importer.filterMode = FilterMode.Point;
                        fileChanged = true;
                    }

                    if (fileChanged)
                    {
                        importer.SaveAndReimport();
                        fixedCount++;
                        Debug.Log($"[SwordsmanSpriteFixer] Fixed PPU to 32 and FilterMode to Point for {relativePath}");
                    }
                }
            }

            if (fixedCount > 0)
            {
                Debug.Log($"[SwordsmanSpriteFixer] Successfully auto-configured {fixedCount} Swordsman sprite sheets!");
            }
        }
    }
}
#endif
