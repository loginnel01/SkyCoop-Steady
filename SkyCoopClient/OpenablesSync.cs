using Il2Cpp;
using Il2CppTLD.PDID;
using MelonLoader;
using SkyCoop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.ParticleSystem.PlaybackState;

namespace SkyCoopClient
{
    public class OpenablesSync
    {
        public const float c_AudiableRange = 2f;

        public static void MaybePlayerAudio(string AudioName, GameObject Obj)
        {
            if (Obj)
            {
                float Distance = Vector3.Distance(GameManager.GetPlayerTransform().position, Obj.transform.position);
                if(Distance < c_AudiableRange)
                {
                    GameAudioManager.PlaySound(AudioName, Obj);
                }
            }
        }
        public static void HandleOpenableSync(string GUID, bool OpenState, bool AllowAudio = true)
        {
            GameObject Obj = PdidTable.GetGameObject(GUID);
            if (Obj)
            {
                OpenClose Openable = Obj.GetComponent<OpenClose>();
                if (Openable)
                {
                    if(!Openable.IsOpen() && OpenState)
                    {
                        string AudioName = Openable.m_OpenAudio;
                        Openable.m_OpenAudio = ""; // Sloppy fix, so Open() won't make a sound. 
                        Openable.Open(!AllowAudio);
                        Openable.m_OpenAudio = AudioName;
                        if (AllowAudio)
                        {
                            MaybePlayerAudio(AudioName, Openable.gameObject);
                        }
                    }else if(Openable.IsOpen() && !OpenState)
                    {
                        string AudioName = Openable.m_CloseAudio;
                        Openable.Close(!AllowAudio);
                        Openable.m_CloseAudio = AudioName;
                        if (AllowAudio)
                        {
                            MaybePlayerAudio(AudioName, Openable.gameObject);
                        }
                    }
                }
            }
        }
        [HarmonyLib.HarmonyPatch(typeof(OpenClose), "PerformInteraction")]
        internal static class PlayerManager_PerformInteraction
        {
            private static void Postfix(OpenClose __instance)
            {
                ObjectGuid GUIDObj = __instance.GetComponent<ObjectGuid>();
                if (GUIDObj)
                {
                    ClientSend.SendOpenableState(GUIDObj.GetPDID(), __instance.IsOpen());
                }
            }
        }

        public static bool s_ApplyingUnlock = false;

        public static void HandleLockUnlocked(string GUID)
        {
            UnlockGameObject(GUID);

            GameObject Obj = PdidTable.GetGameObject(GUID);
            if (Obj)
            {
                Lock L = Obj.GetComponent<Lock>();
                if (L && !string.IsNullOrEmpty(L.m_CompanionLockGuid))
                {
                    UnlockGameObject(L.m_CompanionLockGuid);
                }
            }
        }

        private static void UnlockGameObject(string GUID)
        {
            GameObject Obj = PdidTable.GetGameObject(GUID);
            if (Obj == null)
            {
                return;
            }
            Lock L = Obj.GetComponent<Lock>();
            if (L && L.IsLocked())
            {
                s_ApplyingUnlock = true;
                L.SetLockState(LockState.Unlocked);
                s_ApplyingUnlock = false;
                SkyCoop.Logger.Log($"[lock] unlocked {GUID}");
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(Lock), "SetLockState")]
        internal static class Lock_SetLockState
        {
            private static void Prefix(Lock __instance, LockState State, ref bool __state)
            {
                __state = __instance.IsLocked();
            }

            private static void Postfix(Lock __instance, LockState State, bool __state)
            {
                if (State == LockState.Locked || !__state || s_ApplyingUnlock)
                {
                    return;
                }
                if (!ModMain.IsMultiplayer())
                {
                    return;
                }
                if (ModMain.Client == null || !ModMain.Client.m_IsReady)
                {
                    return;
                }
                ObjectGuid GUIDObj = __instance.GetComponent<ObjectGuid>();
                if (GUIDObj)
                {
                    ClientSend.SendLockUnlocked(GUIDObj.GetPDID());
                }
            }
        }
    }
}
