using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace FantasyGame.EditorTools
{
    /// <summary>
    /// Step 2 of Fantasy Game > Switch to URP (see SwitchToURP.cs). This assembly only compiles once the
    /// Universal RP package is installed. Safe to run again: it reuses the settings it made before.
    /// </summary>
    [InitializeOnLoad]
    public static class URPSetup
    {
        const string Folder = "Assets/_Project/Settings/Rendering";
        const string PipelinePath = Folder + "/URP.asset";
        const string RendererPath = Folder + "/URP_Renderer.asset";
        const string DefaultMaterialPath = Folder + "/Default.mat";
        const string ProjectFolder = "Assets/_Project";

        static URPSetup()
        {
            if (!SessionState.GetBool(SwitchToURP.PendingKey, false)) return;
            SessionState.EraseBool(SwitchToURP.PendingKey);
            EditorApplication.delayCall += Run; // after the editor has finished loading
        }

        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[Switch to URP] Cancelled: open scenes weren't saved.");
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("Switch to URP", "Creating URP settings...", 0.1f);
                var pipeline = CreateOrLoadPipeline();

                GraphicsSettings.defaultRenderPipeline = pipeline;
                ClearQualityOverrides();
                AssetDatabase.SaveAssets();

                EditorUtility.DisplayProgressBar("Switch to URP", "Converting materials...", 0.4f);
                int materials = ConvertMaterials();

                EditorUtility.DisplayProgressBar("Switch to URP", "Fixing scenes and prefabs...", 0.7f);
                Material urpDefault = CreateOrLoadDefaultMaterial();
                int renderers = ReplaceDefaultMaterial(urpDefault);

                AssetDatabase.SaveAssets();
                Debug.Log($"[Switch to URP] Done. URP is active ({PipelinePath}). Converted {materials} material(s) " +
                          $"and swapped the default material on {renderers} object(s). The Built-in pipeline warning should be gone.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // ---------- Pipeline asset ----------

        static UniversalRenderPipelineAsset CreateOrLoadPipeline()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (existing != null) return existing;

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, RendererPath);
            if (renderer.postProcessData == null)
            {
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                EditorUtility.SetDirty(renderer);
            }

            var pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
            AssetDatabase.SaveAssets();
            return pipeline;
        }

        /// <summary>Quality levels with their own pipeline would override the default one; clear them.</summary>
        static void ClearQualityOverrides()
        {
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                if (QualitySettings.renderPipeline != null) QualitySettings.renderPipeline = null;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        // ---------- Materials ----------

        /// <summary>A plain grey URP Lit material that replaces Unity's built-in Default-Material.</summary>
        static Material CreateOrLoadDefaultMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(DefaultMaterialPath);
            if (existing != null) return existing;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return null;
            var mat = new Material(lit) { name = "Default" };
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.3f);
            AssetDatabase.CreateAsset(mat, DefaultMaterialPath);
            return mat;
        }

        /// <summary>Standard / Legacy Diffuse materials in Assets/_Project become URP Lit, keeping colour, texture, smoothness and glow.</summary>
        static int ConvertMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) { Debug.LogError("[Switch to URP] URP Lit shader not found."); return 0; }

            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { ProjectFolder }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat == null || mat.shader == null) continue;
                string name = mat.shader.name;
                if (name != "Standard" && name != "Standard (Specular setup)" && !name.StartsWith("Legacy Shaders/")) continue;

                Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                Texture tex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                float smooth = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f;
                float metal = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
                bool glows = mat.IsKeywordEnabled("_EMISSION");
                Color emission = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;

                Undo.RecordObject(mat, "Convert to URP");
                mat.shader = lit;
                mat.SetColor("_BaseColor", color);
                if (tex != null) mat.SetTexture("_BaseMap", tex);
                mat.SetFloat("_Smoothness", smooth);
                mat.SetFloat("_Metallic", metal);
                if (glows)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emission);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                EditorUtility.SetDirty(mat);
                count++;
            }
            return count;
        }

        // ---------- Scenes and prefabs ----------

        /// <summary>
        /// Unity's built-in Default-Material (on new cubes, planes, capsules) is a Built-in shader and shows pink in URP.
        /// Swap it for URP's default material on every renderer in the project's scenes and prefabs.
        /// </summary>
        static int ReplaceDefaultMaterial(Material urpDefault)
        {
            Material builtin = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Material.mat");
            if (builtin == null || urpDefault == null) return 0;

            int count = 0;
            string activeScene = SceneManager.GetActiveScene().path;

            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { ProjectFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int changed = 0;
                foreach (var root in scene.GetRootGameObjects())
                    changed += Swap(root, builtin, urpDefault);
                if (changed > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                count += changed;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ProjectFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                int changed = Swap(root, builtin, urpDefault);
                if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                count += changed;
            }

            if (!string.IsNullOrEmpty(activeScene)) EditorSceneManager.OpenScene(activeScene, OpenSceneMode.Single);
            return count;
        }

        static int Swap(GameObject root, Material from, Material to)
        {
            int count = 0;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != from) continue;
                    mats[i] = to;
                    changed = true;
                }
                if (!changed) continue;
                renderer.sharedMaterials = mats;
                EditorUtility.SetDirty(renderer);
                count++;
            }
            return count;
        }
    }
}
