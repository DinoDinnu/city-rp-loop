using UnityEngine;
using System.Collections.Generic;

namespace MobileRP.UI
{
    /// <summary>
    /// Serializable layout data for a single HUD element.
    /// </summary>
    [System.Serializable]
    public struct HUDElementLayout
    {
        public string elementId;      // unique id: "minimap", "health", "hunger", "energy", "money", "wanted", "joystickLeft", "joystickRight", "btnInteract", "btnVehicle", "btnRun", "btnAttack"
        public Vector2 anchoredPos;   // position in canvas space
        public Vector2 sizeDelta;     // width, height
        public float rotation;        // degrees
        public float opacity;         // 0-1
        public bool visible;          // toggle on/off
    }

    /// <summary>
    /// A complete HUD preset containing layouts for all elements.
    /// </summary>
    [System.Serializable]
    public sealed class HUDPreset
    {
        public string presetName;                 // "Classic", "Minimal", "LeftHand", "RightHand", "LargeButtons", "Custom1", "Custom2", "Custom3"
        public List<HUDElementLayout> elements = new List<HUDElementLayout>();
        public bool isBuiltIn = false;

        public HUDPreset() { }
        public HUDPreset(string name, bool builtIn = false) { presetName = name; isBuiltIn = builtIn; }
    }

    /// <summary>
    /// Static library of built-in presets and helpers to create defaults.
    /// </summary>
    public static class HUDPresetLibrary
    {
        // Canvas reference resolution (matches UI Canvas Scaler)
        public const float CanvasWidth = 1080f;
        public const float CanvasHeight = 1920f;

        /// <summary>Returns a fresh Classic preset (portrait phone, right-hand thumb zone).</summary>
        public static HUDPreset CreateClassic()
        {
            var p = new HUDPreset("Classic", true);
            float w = CanvasWidth, h = CanvasHeight;
            p.elements.AddRange(new[]
            {
                new HUDElementLayout { elementId = "minimap", anchoredPos = new Vector2(w * 0.5f - 120, h * 0.5f - 120), sizeDelta = new Vector2(200, 200), rotation = 0f, opacity = 0.9f, visible = true },
                new HUDElementLayout { elementId = "health", anchoredPos = new Vector2(-w * 0.5f + 80, h * 0.5f - 60), sizeDelta = new Vector2(120, 30), rotation = 0f, opacity = 1f, visible = true },
                new HUDElementLayout { elementId = "hunger", anchoredPos = new Vector2(-w * 0.5f + 80, h * 0.5f - 100), sizeDelta = new Vector2(120, 30), rotation = 0f, opacity = 1f, visible = true },
                new HUDElementLayout { elementId = "energy", anchoredPos = new Vector2(-w * 0.5f + 80, h * 0.5f - 140), sizeDelta = new Vector2(120, 30), rotation = 0f, opacity = 1f, visible = true },
                new HUDElementLayout { elementId = "money", anchoredPos = new Vector2(w * 0.5f - 100, h * 0.5f - 60), sizeDelta = new Vector2(160, 40), rotation = 0f, opacity = 1f, visible = true },
                new HUDElementLayout { elementId = "wanted", anchoredPos = new Vector2(w * 0.5f - 100, h * 0.5f - 110), sizeDelta = new Vector2(160, 30), rotation = 0f, opacity = 1f, visible = true },
                new HUDElementLayout { elementId = "joystickLeft", anchoredPos = new Vector2(-w * 0.5f + 120, -h * 0.5f + 120), sizeDelta = new Vector2(200, 200), rotation = 0f, opacity = 0.7f, visible = true },
                new HUDElementLayout { elementId = "joystickRight", anchoredPos = new Vector2(w * 0.5f - 120, -h * 0.5f + 120), sizeDelta = new Vector2(200, 200), rotation = 0f, opacity = 0.7f, visible = true },
                new HUDElementLayout { elementId = "btnInteract", anchoredPos = new Vector2(w * 0.5f - 100, -h * 0.5f + 200), sizeDelta = new Vector2(80, 80), rotation = 0f, opacity = 0.8f, visible = true },
                new HUDElementLayout { elementId = "btnVehicle", anchoredPos = new Vector2(w * 0.5f - 200, -h * 0.5f + 120), sizeDelta = new Vector2(80, 80), rotation = 0f, opacity = 0.8f, visible = true },
                new HUDElementLayout { elementId = "btnRun", anchoredPos = new Vector2(-w * 0.5f + 200, -h * 0.5f + 120), sizeDelta = new Vector2(80, 80), rotation = 0f, opacity = 0.8f, visible = true },
                new HUDElementLayout { elementId = "btnAttack", anchoredPos = new Vector2(w * 0.5f - 100, -h * 0.5f + 300), sizeDelta = new Vector2(80, 80), rotation = 0f, opacity = 0.8f, visible = true },
            });
            return p;
        }

        /// <summary>Minimal preset: only essential bars, no minimap, small joysticks.</summary>
        public static HUDPreset CreateMinimal()
        {
            var p = new HUDPreset("Minimal", true);
            float w = CanvasWidth, h = CanvasHeight;
            p.elements.AddRange(new[]
            {
                new HUDElementLayout { elementId = "health", anchoredPos = new Vector2(-w * 0.5f + 60, h * 0.5f - 40), sizeDelta = new Vector2(100, 20), rotation = 0f, opacity = 0.9f, visible = true },
                new HUDElementLayout { elementId = "hunger", anchoredPos = new Vector2(-w * 0.5f + 60, h * 0.5f - 70), sizeDelta = new Vector2(100, 20), rotation = 0f, opacity = 0.9f, visible = true },
                new HUDElementLayout { elementId = "energy", anchoredPos = new Vector2(-w * 0.5f + 60, h * 0.5f - 100), sizeDelta = new Vector2(100, 20), rotation = 0f, opacity = 0.9f, visible = true },
                new HUDElementLayout { elementId = "money", anchoredPos = new Vector2(w * 0.5f - 80, h * 0.5f - 40), sizeDelta = new Vector2(120, 30), rotation = 0f, opacity = 0.9f, visible = true },
                new HUDElementLayout { elementId = "joystickLeft", anchoredPos = new Vector2(-w * 0.5f + 80, -h * 0.5f + 80), sizeDelta = new Vector2(140, 140), rotation = 0f, opacity = 0.5f, visible = true },
                new HUDElementLayout { elementId = "joystickRight", anchoredPos = new Vector2(w * 0.5f - 80, -h * 0.5f + 80), sizeDelta = new Vector2(140, 140), rotation = 0f, opacity = 0.5f, visible = true },
                new HUDElementLayout { elementId = "btnInteract", anchoredPos = new Vector2(w * 0.5f - 70, -h * 0.5f + 140), sizeDelta = new Vector2(60, 60), rotation = 0f, opacity = 0.7f, visible = true },
                new HUDElementLayout { elementId = "btnVehicle", anchoredPos = new Vector2(w * 0.5f - 140, -h * 0.5f + 80), sizeDelta = new Vector2(60, 60), rotation = 0f, opacity = 0.7f, visible = true },
            });
            // hide minimap, wanted, run, attack
            p.elements.AddRange(new[]
            {
                new HUDElementLayout { elementId = "minimap", anchoredPos = Vector2.zero, sizeDelta = Vector2.zero, rotation = 0f, opacity = 0f, visible = false },
                new HUDElementLayout { elementId = "wanted", anchoredPos = Vector2.zero, sizeDelta = Vector2.zero, rotation = 0f, opacity = 0f, visible = false },
                new HUDElementLayout { elementId = "btnRun", anchoredPos = Vector2.zero, sizeDelta = Vector2.zero, rotation = 0f, opacity = 0f, visible = false },
                new HUDElementLayout { elementId = "btnAttack", anchoredPos = Vector2.zero, sizeDelta = Vector2.zero, rotation = 0f, opacity = 0f, visible = false },
            });
            return p;
        }

        /// <summary>Left-hand preset: joystick left, buttons right (for left-handed players).</summary>
        public static HUDPreset CreateLeftHand()
        {
            var p = CreateClassic();
            p.presetName = "LeftHand";
            // Swap joysticks and button clusters
            for (int i = 0; i < p.elements.Count; i++)
            {
                var e = p.elements[i];
                if (e.elementId == "joystickLeft") e.anchoredPos = new Vector2(-CanvasWidth * 0.5f + 120, -CanvasHeight * 0.5f + 120);
                else if (e.elementId == "joystickRight") e.anchoredPos = new Vector2(CanvasWidth * 0.5f - 120, -CanvasHeight * 0.5f + 120);
                else if (e.elementId == "btnInteract") e.anchoredPos = new Vector2(-CanvasWidth * 0.5f + 100, -CanvasHeight * 0.5f + 200);
                else if (e.elementId == "btnVehicle") e.anchoredPos = new Vector2(-CanvasWidth * 0.5f + 200, -CanvasHeight * 0.5f + 120);
                else if (e.elementId == "btnRun") e.anchoredPos = new Vector2(CanvasWidth * 0.5f - 200, -CanvasHeight * 0.5f + 120);
                else if (e.elementId == "btnAttack") e.anchoredPos = new Vector2(-CanvasWidth * 0.5f + 100, -CanvasHeight * 0.5f + 300);
                p.elements[i] = e;
            }
            return p;
        }

        /// <summary>Right-hand preset: classic but buttons larger on right side.</summary>
        public static HUDPreset CreateRightHand()
        {
            var p = CreateClassic();
            p.presetName = "RightHand";
            return p; // Classic is already right-hand oriented
        }

        /// <summary>Large buttons preset: bigger touch targets for accessibility.</summary>
        public static HUDPreset CreateLargeButtons()
        {
            var p = CreateClassic();
            p.presetName = "LargeButtons";
            for (int i = 0; i < p.elements.Count; i++)
            {
                var e = p.elements[i];
                if (e.elementId.StartsWith("btn") || e.elementId.StartsWith("joystick"))
                {
                    e.sizeDelta *= 1.5f;
                    e.opacity = Mathf.Min(1f, e.opacity + 0.1f);
                }
                p.elements[i] = e;
            }
            return p;
        }

        /// <summary>Returns all built-in presets in order.</summary>
        public static List<HUDPreset> GetBuiltInPresets()
        {
            return new List<HUDPreset>
            {
                CreateClassic(),
                CreateMinimal(),
                CreateLeftHand(),
                CreateRightHand(),
                CreateLargeButtons()
            };
        }

        /// <summary>Creates an empty custom preset with current layout copied from another preset.</summary>
        public static HUDPreset CreateCustom(string name, HUDPreset source = null)
        {
            var p = new HUDPreset(name, false);
            if (source != null)
            {
                foreach (var e in source.elements)
                    p.elements.Add(e);
            }
            else
            {
                foreach (var e in CreateClassic().elements)
                    p.elements.Add(e);
            }
            return p;
        }
    }

    /// <summary>
    /// Runtime manager for HUD layouts and the active preset. Persists through SaveLoad.
    /// </summary>
    public sealed class HUDPresets : MonoBehaviour
    {
        public static HUDPresets Instance { get; private set; }

        [SerializeField] private int activePresetIndex = 0;

        private readonly List<HUDPreset> _presets = new List<HUDPreset>();

        public int ActivePresetIndex => activePresetIndex;
        public IReadOnlyList<HUDPreset> Presets => _presets;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureDefaults();
        }

        private void EnsureDefaults()
        {
            if (_presets.Count == 0)
                _presets.AddRange(HUDPresetLibrary.GetBuiltInPresets());
        }

        /// <summary>Returns each stored preset serialized as JSON.</summary>
        public string[] GetAllPresetsJson()
        {
            EnsureDefaults();
            var result = new string[_presets.Count];
            for (int i = 0; i < _presets.Count; i++)
                result[i] = JsonUtility.ToJson(_presets[i]);
            return result;
        }

        /// <summary>Replaces stored presets from JSON strings produced by GetAllPresetsJson.</summary>
        public void LoadPresetsFromJson(string[] presetsJson)
        {
            if (presetsJson == null || presetsJson.Length == 0) return;
            _presets.Clear();
            foreach (string json in presetsJson)
            {
                if (string.IsNullOrEmpty(json)) continue;
                try
                {
                    var preset = JsonUtility.FromJson<HUDPreset>(json);
                    if (preset != null) _presets.Add(preset);
                }
                catch (System.Exception)
                {
                    // Skip malformed presets and keep loading the rest.
                }
            }
            if (_presets.Count == 0) _presets.AddRange(HUDPresetLibrary.GetBuiltInPresets());
        }

        /// <summary>Selects the active preset by index (clamped to valid range).</summary>
        public void SetActivePreset(int index)
        {
            EnsureDefaults();
            activePresetIndex = Mathf.Clamp(index, 0, Mathf.Max(0, _presets.Count - 1));
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
