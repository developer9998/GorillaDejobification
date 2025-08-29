using GorillaNetworking;
using HarmonyLib;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace GorillaDejobification
{
    [HarmonyPatch(typeof(VRRigJobManager))]
    [HarmonyPriority(Priority.VeryHigh)]
    [HarmonyWrapSafe]
    internal class Patches
    {
        private static readonly Dictionary<Transform, float3x2> origins = [];

        [HarmonyPatch(nameof(VRRigJobManager.Awake))]
        public static bool AwakePatch(VRRigJobManager __instance)
        {
            VRRigJobManager._instance = __instance;
            return false;
        }

        [HarmonyPatch(nameof(VRRigJobManager.Update))]
        public static bool UpdatePatch(VRRigJobManager __instance)
        {
            for (int i = 0; i < __instance.actualListSz; i++)
            {
                VRRig rig = __instance.rigList[i];
                rig.RemoteRigUpdate();
                rig.transform.position = rig.jobPos;
                rig.transform.rotation = rig.jobRotation;
            }

            return false;
        }

        [HarmonyPatch(nameof(VRRigJobManager.RegisterVRRig))]
        public static bool AddRigPatch(VRRigJobManager __instance, VRRig rig)
        {
            if (!__instance.rigList.Contains(rig))
            {
                __instance.rigList.Add(rig);
                __instance.actualListSz++;

                float3 position = new(__instance.transform.position.x, __instance.transform.position.y, __instance.transform.position.z);
                float3 eulerAngles = new(__instance.transform.eulerAngles.x, __instance.transform.eulerAngles.y, __instance.transform.eulerAngles.z);
                float3x2 value = new(position, eulerAngles);
                origins.AddOrUpdate(__instance.transform, value);
            }

            return false;
        }

        [HarmonyPatch(nameof(VRRigJobManager.DeregisterVRRig))]
        public static bool RemoveRigPatch(VRRigJobManager __instance, VRRig rig)
        {
            if (__instance.rigList.Contains(rig))
            {
                __instance.rigList.Remove(rig);
                __instance.actualListSz--;

                if (origins.TryGetValue(__instance.transform, out float3x2 value))
                {
                    float3 position = value.c0;
                    __instance.transform.position = new(position.x, position.y, position.z);
                    float3 eulerAngles = value.c1;
                    __instance.transform.rotation = Quaternion.Euler(eulerAngles.x, eulerAngles.y, eulerAngles.z);
                    origins.Remove(__instance.transform);
                }
            }

            return false;
        }

        [HarmonyPatch(nameof(VRRigJobManager.OnDestroy))]
        public static bool DestroyPatch(VRRigJobManager __instance)
        {
            if (VRRigJobManager._instance == __instance) VRRigJobManager._instance = null;
            return false;
        }
    }
}
