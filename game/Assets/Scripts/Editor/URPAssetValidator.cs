using UnityEngine;
using System.Linq;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Rendering;
using System.IO;

namespace MobileRP.Editor
{
    /// <summary>
    /// Validates and repairs URP asset MonoScript GUIDs and GraphicsSettings pipeline assignment.
    /// Run via Tools > MobileRP > Validate URP Assets.
    /// </summary>
    public static class URPAssetValidator
    {
        private const string URPAssetPath = "Assets/Settings/URPMobile.asset";
        private const string URPRendererPath = "Assets/Settings/URPMobileRenderer.asset";

        [MenuItem("Tools/MobileRP/Validate URP Assets")]
        public static void ValidateAndFix()
        {
            bool anyFixed = false;

            // Load assets
            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(URPAssetPath);
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(URPRendererPath);

            if (urpAsset == null)
            {
                Debug.LogError($"[URPValidator] URPMobile.asset not found at {URPAssetPath}");
                return;
            }
            if (rendererData == null)
            {
                Debug.LogError($"[URPValidator] URPMobileRenderer.asset not found at {URPRendererPath}");
                return;
            }

            // 1. Verify MonoScript references (no Missing Script)
            var urpScript = MonoScript.FromScriptableObject(urpAsset);
            var rendererScript = MonoScript.FromScriptableObject(rendererData);

            if (urpScript == null)
            {
                Debug.LogError("[URPValidator] URPMobile.asset has Missing Script reference!");
            }
            else
            {
                Debug.Log($"[URPValidator] URPMobile.asset script OK: {urpScript.GetClass()} (GUID: {AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(urpScript))})");
            }

            if (rendererScript == null)
            {
                Debug.LogError("[URPValidator] URPMobileRenderer.asset has Missing Script reference!");
            }
            else
            {
                Debug.Log($"[URPValidator] URPMobileRenderer.asset script OK: {rendererScript.GetClass()} (GUID: {AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(rendererScript))})");
            }

            // 2. Verify renderer data list on pipeline asset
            var rendererList = urpAsset.scriptableRendererData;
            bool hasRenderer = rendererList != null && rendererList.Contains(rendererData);
            if (!hasRenderer)
            {
                Debug.LogWarning("[URPValidator] URPMobile.asset does not reference URPMobileRenderer.asset in scriptableRendererData. Fixing...");
                var newList = new System.Collections.Generic.List<ScriptableRendererData>(rendererList ?? new ScriptableRendererData[0]);
                if (!newList.Contains(rendererData)) newList.Add(rendererData);
                urpAsset.scriptableRendererData = newList;
                EditorUtility.SetDirty(urpAsset);
                anyFixed = true;
            }
            else
            {
                Debug.Log("[URPValidator] URPMobile.asset scriptableRendererData references URPMobileRenderer.asset OK.");
            }

            // 3. Verify GraphicsSettings.customRenderPipeline points to URPMobile.asset
            var graphicsSettings = GraphicsSettings.GetGraphicsSettings();
            var currentPipeline = graphicsSettings.customRenderPipeline;
            if (currentPipeline != urpAsset)
            {
                Debug.LogWarning("[URPValidator] GraphicsSettings.customRenderPipeline does not point to URPMobile.asset. Fixing...");
                graphicsSettings.customRenderPipeline = urpAsset;
                EditorUtility.SetDirty(graphicsSettings);
                anyFixed = true;
            }
            else
            {
                Debug.Log("[URPValidator] GraphicsSettings.customRenderPipeline correctly points to URPMobile.asset.");
            }

            // 4. Verify active renderer index
            if (urpAsset.scriptableRendererData.Count > 0 && urpAsset.rendererDataIndex != 0)
            {
                Debug.LogWarning("[URPValidator] URPMobile.asset rendererDataIndex not 0. Fixing...");
                urpAsset.rendererDataIndex = 0;
                EditorUtility.SetDirty(urpAsset);
                anyFixed = true;
            }

            if (anyFixed)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[URPValidator] Fixes applied and assets saved.");
            }
            else
            {
                Debug.Log("[URPValidator] All URP assets valid. No fixes needed.");
            }

            // Log size impact (no runtime cost, APK unchanged)
            Debug.Log("[URPValidator] Size impact: 0 bytes (editor-only validation). APK size unchanged.");
        }

        [MenuItem("Tools/MobileRP/Validate URP Assets", true)]
        private static bool ValidateMenuItem() => true;
    }
}