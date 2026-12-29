using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace SkyCoopClient
{
    public static class DecalGuard
    {
        public static int s_Fixed = 0;

        static void FixNormal(DecalProjectorInstance __0)
        {
            if (__0 == null) return;
            Vector3 normal = __0.m_Normal;
            if (normal.sqrMagnitude > 1e-8f && !float.IsNaN(normal.x)) return;
            __0.m_Normal = Vector3.up;
            s_Fixed++;
            if (s_Fixed == 1 || s_Fixed % 100 == 0)
            {
                SkyCoopServer.Diag.Net($"decal without normal fixed ({__0.m_DecalName}, total {s_Fixed})");
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(DynamicDecalsManager), "AddDynamicDecalProjector")]
        private static class DynamicDecalsManager_Add
        {
            private static void Prefix(DecalProjectorInstance __0) => FixNormal(__0);
        }

        [HarmonyLib.HarmonyPatch(typeof(DynamicDecalsManager), "CalculateDecalTransform")]
        private static class DynamicDecalsManager_Calc
        {
            private static void Prefix(DecalProjectorInstance __0) => FixNormal(__0);
        }
    }
}
