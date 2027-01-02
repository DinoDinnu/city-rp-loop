using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.IO;

#if UNITY_EDITOR
using UnityEditor;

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
                UnityEngine.Debug.LogError($"[URPValidator] URPMobile.asset not found at {URPAssetPath}");
                return;
            }
            if (rendererData == null)
            {
                UnityEngine.Debug.LogError($"[URPValidator] URPMobileRenderer.asset not found at {URPRendererPath}");
                return;
            }

            // 1. Verify MonoScript references (no Missing Script)
            var urpScript = MonoScript.FromScriptableObject(urpAsset);
            var rendererScript = MonoScript.FromScriptableObject(rendererData);

            if (urpScript == null)
            {
                UnityEngine.Debug.LogError("[URPValidator] URPMobile.asset has Missing Script reference!");
            }
            else
            {
                UnityEngine.Debug.Log($"[URPValidator] URPMobile.asset script OK: {urpScript.GetClass()} (GUID: {AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(urpScript))})");
            }

            if (rendererScript == null)
            {
                UnityEngine.Debug.LogError("[URPValidator] URPMobileRenderer.asset has Missing Script reference!");
            }
            else
            {
                UnityEngine.Debug.Log($"[URPValidator] URPMobileRenderer.asset script OK: {rendererScript.GetClass()} (GUID: {AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(rendererScript))})");
            }

            // 2. Verify renderer data list on pipeline asset via SerializedObject
            // (URP exposes m_RendererDataList/m_DefaultRendererIndex as serialized fields,
            // not as public properties in Unity 2022.3).
            var serializedAsset = new SerializedObject(urpAsset);
            var rendererListProp = serializedAsset.FindProperty("m_RendererDataList");
            var rendererIndexProp = serializedAsset.FindProperty("m_DefaultRendererIndex");

            bool hasRenderer = false;
            if (rendererListProp != null && rendererListProp.isArray)
            {
                for (int i = 0; i < rendererListProp.arraySize; i++)
                {
                    if (rendererListProp.GetArrayElementAtIndex(i).objectReferenceValue == rendererData)
                    {
                        hasRenderer = true;
                        break;
                    }
                }
            }

            if (!hasRenderer && rendererListProp != null && rendererListProp.isArray)
            {
                UnityEngine.Debug.LogWarning("[URPValidator] URPMobile.asset does not reference URPMobileRenderer.asset in m_RendererDataList. Fixing...");
                int index = rendererListProp.arraySize;
                rendererListProp.InsertArrayElementAtIndex(index);
                rendererListProp.GetArrayElementAtIndex(index).objectReferenceValue = rendererData;
                anyFixed = true;
            }
            else if (hasRenderer)
            {
                UnityEngine.Debug.Log("[URPValidator] URPMobile.asset m_RendererDataList references URPMobileRenderer.asset OK.");
            }
            else
            {
                UnityEngine.Debug.LogWarning("[URPValidator] URPMobile.asset has no m_RendererDataList property; skipping renderer list check.");
            }

            // 4. Verify default renderer index
            if (rendererIndexProp != null && rendererIndexProp.intValue != 0)
            {
                UnityEngine.Debug.LogWarning("[URPValidator] URPMobile.asset default renderer index not 0. Fixing...");
                rendererIndexProp.intValue = 0;
                anyFixed = true;
            }

            if (serializedAsset.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(urpAsset);
                anyFixed = true;
            }

            // 3. Verify GraphicsSettings default render pipeline points to URPMobile.asset
            var currentPipeline = GraphicsSettings.defaultRenderPipeline;
            if (currentPipeline != urpAsset)
            {
                UnityEngine.Debug.LogWarning("[URPValidator] GraphicsSettings.defaultRenderPipeline does not point to URPMobile.asset. Fixing...");
                GraphicsSettings.defaultRenderPipeline = urpAsset;
                anyFixed = true;
            }
            else
            {
                UnityEngine.Debug.Log("[URPValidator] GraphicsSettings.defaultRenderPipeline correctly points to URPMobile.asset.");
            }

            if (anyFixed)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                UnityEngine.Debug.Log("[URPValidator] Fixes applied and assets saved.");
            }
            else
            {
                UnityEngine.Debug.Log("[URPValidator] All URP assets valid. No fixes needed.");
            }

            // Log size impact (no runtime cost, APK unchanged)
            UnityEngine.Debug.Log("[URPValidator] Size impact: 0 bytes (editor-only validation). APK size unchanged.");
        }

        [MenuItem("Tools/MobileRP/Validate URP Assets", true)]
        private static bool ValidateMenuItem() => true;
    }
}
#endif

