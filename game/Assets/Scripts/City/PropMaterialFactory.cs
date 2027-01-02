using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MobileRP.City
{
    /// <summary>
    /// Factory for creating and validating the shared prop material.
    /// Ensures URP Lit shader with _BaseColor property for GPU instancing.
    /// </summary>
    public static class PropMaterialFactory
    {
        private static Material _sharedPropMaterial;
        private static bool _validated;

        /// <summary>
        /// Gets the shared prop material, creating it with URP Lit if needed.
        /// </summary>
        public static Material GetPropMaterial()
        {
            if (_sharedPropMaterial != null) return _sharedPropMaterial;

            // Try to find existing URP Lit material in resources or create new
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                UnityEngine.Debug.LogWarning("[MobileRP] PropMaterialFactory: URP Lit shader not found. Props may render magenta. Ensure URP is installed and configured.");
                _sharedPropMaterial = new Material(Shader.Find("Standard")); // fallback
                _sharedPropMaterial.name = "SharedPropMaterial_Fallback";
                _sharedPropMaterial.enableInstancing = true;
                ValidateMaterial(_sharedPropMaterial);
                return _sharedPropMaterial;
            }

            _sharedPropMaterial = new Material(shader);
            _sharedPropMaterial.name = "SharedPropMaterial_URPLit";
            _sharedPropMaterial.enableInstancing = true;

            // Validate _BaseColor property exists
            ValidateMaterial(_sharedPropMaterial);
            return _sharedPropMaterial;
        }

        /// <summary>
        /// Validates that the material uses a shader with _BaseColor property.
        /// Logs warning if missing (would cause magenta/white rendering).
        /// </summary>
        public static void ValidateMaterial(Material mat)
        {
            if (_validated) return;
            _validated = true;

            if (mat == null)
            {
                UnityEngine.Debug.LogWarning("[MobileRP] PropMaterialFactory: Material is null.");
                return;
            }

            if (!mat.HasProperty("_BaseColor"))
            {
                UnityEngine.Debug.LogWarning("[MobileRP] PropMaterialFactory: Material '" + mat.name + "' uses shader '" + mat.shader.name + "' which lacks _BaseColor property. Props may render magenta/white. Expected URP Lit shader.");
            }
            else
            {
                UnityEngine.Debug.Log("[MobileRP] PropMaterialFactory: Material '" + mat.name + "' validated with _BaseColor on shader '" + mat.shader.name + "'.");
            }
        }

        /// <summary>
        /// Ensures a renderer uses the validated prop material.
        /// </summary>
        public static void ApplyToRenderer(Renderer r)
        {
            if (r == null) return;
            var mat = GetPropMaterial();
            if (r.sharedMaterial != mat) r.sharedMaterial = mat;
            ValidateMaterial(mat);
        }
    }
}
