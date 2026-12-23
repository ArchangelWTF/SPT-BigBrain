using DrakiaXYZ.BigBrain.Brains;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace DrakiaXYZ.BigBrain.Patches
{
    internal class BotStandartBotBrainActivatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(StandartBotBrain), nameof(StandartBotBrain.Activate));
        }

        [PatchPostfix]
        public static void PatchPostfix(StandartBotBrain __instance)
        {
            // Everything in this method should be in a try block because an exception will "break" the bot's brain
            try
            {
                BrainManager.Instance.OnBrainActivated(__instance._owner);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Could not set up custom layers for {__instance._owner.Profile.Nickname} ({__instance._owner.name})");
                Logger.LogError(ex);
            }
        }
    }
}
