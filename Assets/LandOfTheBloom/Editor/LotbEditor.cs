// =====================================================================
// LAND OF THE BLOOM — alat editor: pengaturan impor tekstur piksel + pembuat scene otomatis
// Menu: Tools > Land of the Bloom > ...
// =====================================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LandOfTheBloom.EditorTools
{
    // Semua PNG di Resources/LOTB diimpor sebagai tekstur piksel tajam: Point, tanpa kompresi,
    // tanpa mipmap, TANPA dipaksa ke ukuran pangkat dua (penting: frame animasi dipotong per piksel).
    public class LotbTexturePostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/LOTB/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.filterMode = System.IO.Path.GetFileName(assetPath).StartsWith("portrait_") ? FilterMode.Bilinear : FilterMode.Point;  // potret anime halus
            ti.mipmapEnabled = System.IO.Path.GetFileName(assetPath).StartsWith("portrait_");
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 4096;
            ti.sRGBTexture = true;
        }
    }

    public static class LotbMenu
    {
        const string Root = "Assets/LandOfTheBloom";

        [UnityEditor.MenuItem("Tools/Land of the Bloom/1. Impor Ulang Aset (piksel tajam)")]
        public static void Reimport()
        {
            string dir = FindRoot() + "/Resources/LOTB";
            if (!AssetDatabase.IsValidFolder(dir)) { EditorUtility.DisplayDialog("Land of the Bloom", "Folder " + dir + " tidak ditemukan.", "OK"); return; }
            AssetDatabase.ImportAsset(dir, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[LOTB] Aset diimpor ulang dengan pengaturan piksel.");
        }

        [UnityEditor.MenuItem("Tools/Land of the Bloom/2. Buat Scene Game")]
        public static void CreateScene()
        {
            string root = FindRoot();
            EnsureSpriteMaterial(root);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.transform.position = new Vector3(0, 8.4375f, -10);
            var gm = new GameObject("GameManager"); var g = gm.AddComponent<GameManager>(); g.worldCamera = cam;
            string path = root + "/LandOfTheBloom.unity";
            EditorSceneManager.SaveScene(scene, path);
            // jadikan scene pertama di Build Settings
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(path, true) };
            foreach (var s in EditorBuildSettings.scenes) if (s.path != path) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
            EditorUtility.DisplayDialog("Land of the Bloom", "Scene dibuat: " + path + "\nTekan Play untuk mulai.", "OK");
        }

        // material sprite tanpa cahaya disimpan di Resources supaya ikut ke build
        static void EnsureSpriteMaterial(string root)
        {
            string path = root + "/Resources/LOTB_SpriteUnlit.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null) return;
            AssetDatabase.CreateAsset(new Material(sh), path);
            AssetDatabase.SaveAssets();
        }

        static string FindRoot()
        {
            if (AssetDatabase.IsValidFolder(Root)) return Root;
            foreach (var guid in AssetDatabase.FindAssets("LotbGame t:MonoScript"))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
                string dir = Path.GetDirectoryName(Path.GetDirectoryName(p)).Replace('\\', '/');
                return dir;
            }
            return Root;
        }
    }
}
