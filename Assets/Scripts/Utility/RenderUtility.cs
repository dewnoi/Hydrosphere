using UnityEngine;

namespace Hydrosphere.Utility
{
    public static class RenderUtility
    {
        private const string k_MaterialProbeObjectName = "SpriteMaterialProbe";

        private static Material s_defaultSpriteMaterial;

        // A new SpriteRenderer receives the render pipeline's default sprite material,
        // so borrowing it avoids a Shader.Find that could fail in builds.
        public static Material DefaultSpriteMaterial
        {
            get
            {
                if (s_defaultSpriteMaterial == null)
                {
                    GameObject probeObject = new GameObject(k_MaterialProbeObjectName);
                    s_defaultSpriteMaterial = probeObject.AddComponent<SpriteRenderer>().sharedMaterial;
                    Object.Destroy(probeObject);
                }
                return s_defaultSpriteMaterial;
            }
        }
    }
}
