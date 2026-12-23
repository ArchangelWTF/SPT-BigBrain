using BepInEx;
using BepInEx.Unity.IL2CPP;
using DrakiaXYZ.BigBrain.Patches;
using System;
using System.Diagnostics;

namespace DrakiaXYZ.BigBrain
{
    [BepInPlugin("xyz.drakia.bigbrain", "DrakiaXYZ-BigBrain", BuildInfo.Version)]
    [BepInDependency("com.sptushonka.core", BepInDependency.DependencyFlags.HardDependency)]
    internal class BigBrainPlugin : BasePlugin
    {
        // This needs to be initialized because other mods could interact with BrainManager before this plugin has loaded
        internal static BepInEx.Logging.ManualLogSource BigBrainLogger { get; private set; } = new BepInEx.Logging.ManualLogSource("DrakiaXYZ-BigBrain");

        public override void Load()
        {
            Log.LogInfo("Loading: DrakiaXYZ-BigBrain");
            BigBrainLogger = Log;

            int tarkovBuild = FileVersionInfo.GetVersionInfo(BepInEx.Paths.ExecutablePath).FilePrivatePart;
            if (tarkovBuild != BuildInfo.TarkovBuild)
            {
                throw new Exception($"This version of BigBrain was built for Tarkov {BuildInfo.TarkovBuild}, but you are running {tarkovBuild}. Please download the correct version");
            }

            try
            {
                // The wrappers register with il2cpp on first use in raid. Registering them here, before the game
                // initialises, leaves the item factory without presets and breaks profile selection
                new BotStandartBotBrainActivatePatch().Enable();
            }
            catch (Exception ex)
            {
                Log.LogError($"{GetType().Name}: {ex}");
                throw;
            }

            Log.LogInfo("Completed: DrakiaXYZ-BigBrain");
        }
    }
}
