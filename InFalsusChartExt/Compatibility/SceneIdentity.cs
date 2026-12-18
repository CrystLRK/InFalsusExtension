#if LAYER_CANVAS
global using SceneKey = System.UInt64;
#else
global using SceneKey = System.Int32;
#endif
using UnityEngine.SceneManagement;

namespace InFalsusChartExt
{
    internal static class SceneIdentity
    {
        // Unity 6.6 strips the legacy conversion operators. Preserve all bits,
        // including the generation, for the entire lifetime of the owner.
        internal static SceneKey IdentityKey(this Scene scene) =>
#if LAYER_CANVAS
            scene.handle.m_Value.m_rawData;
#else
            scene.handle;
#endif
    }
}
