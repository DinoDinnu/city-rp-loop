using UnityEngine;
using MobileRP.Core;

namespace MobileRP.Core
{
    /// <summary>
    /// Lightweight MonoBehaviour hook for SaveLoad lifecycle.
    /// Calls Initialize on start and UpdateAutosave each frame.
    /// </summary>
    public sealed class SaveLoadManager : MonoBehaviour
    {
        private void Start()
        {
            SaveLoad.Initialize();
        }

        private void Update()
        {
            SaveLoad.UpdateAutosave();
        }
    }
}
