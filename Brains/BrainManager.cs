using DrakiaXYZ.BigBrain.Internal;
using EFT;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DrakiaXYZ.BigBrain.Brains
{
    public class BrainManager
    {
        public const int START_LAYER_ID = 9000;
        public const int START_LOGIC_ID = 9000;

        private static BrainManager _instance;
        internal static BrainManager Instance
        {
            get 
            { 
                if (_instance == null)
                {
                    _instance = new BrainManager();
                }

                return _instance; 
            }
        }

        private static List<WildSpawnType> _allWildSpawnTypes;
        internal static List<WildSpawnType> AllWildSpawnTypes
        {
            get
            {
                if (_allWildSpawnTypes == null)
                {
                    _allWildSpawnTypes = Enum.GetValues(typeof(WildSpawnType))
                        .Cast<WildSpawnType>()
                        .ToList();
                }

                return _allWildSpawnTypes;
            }
        }

        private static int _currentLayerId = START_LAYER_ID;
        
        internal Dictionary<int, LayerInfo> CustomLayers = new Dictionary<int, LayerInfo>();
        internal Dictionary<Type, int> CustomLogics = new Dictionary<Type, int>();
        internal List<Type> CustomLogicList = new List<Type>();
        internal List<ExcludeLayerInfo> ExcludeLayers = new List<ExcludeLayerInfo>();
        // Keyed by profile id. An interop wrapper is not a stable dictionary key
        internal Dictionary<string, BotBrainState> ActivatedBots = new Dictionary<string, BotBrainState>();
        internal List<ExcludedLayerInfo> ExcludedLayers = new List<ExcludedLayerInfo>();

        // Allow modders to access read-only collections of the brain layers added/removed and custom logics used by bots
        public static IReadOnlyDictionary<int, LayerInfo> CustomLayersReadOnly => Instance.CustomLayers.ToDictionary(i => i.Key, i => i.Value);
        public static IReadOnlyDictionary<Type, int> CustomLogicsReadOnly => Instance.CustomLogics.ToDictionary(i => i.Key, i => i.Value);
        public static IReadOnlyList<ExcludeLayerInfo> ExcludeLayersReadOnly => Instance.ExcludeLayers.AsReadOnly();
        public static int ExcludedLayerCount => Instance.ExcludeLayers.Count;

        // Hide the constructor so we can have this as a guaranteed singleton
        private BrainManager() { }

        public class LayerInfo : AbstractLayerInfo
        {
            public Type customLayerType { get; private set; }
            public int customLayerPriority { get; private set; }
            public int customLayerId { get; private set; }

            public IReadOnlyList<string> CustomLayerBrains => brainNames.AsReadOnly();
            public IReadOnlyList<WildSpawnType> CustomLayerRoles => roles.AsReadOnly();

            public LayerInfo(Type layerType, List<string> layerBrains, int layerPriority, int layerId)
            {
                customLayerType = layerType;
                brainNames = layerBrains;
                customLayerPriority = layerPriority;
                customLayerId = layerId;

                roles = AllWildSpawnTypes;
            }

            public LayerInfo(Type layerType, List<string> layerBrains, int layerPriority, int layerId, List<WildSpawnType> roles)
                : this(layerType, layerBrains, layerPriority, layerId)
            {
                base.roles = roles;
            }
        }

        public class ExcludeLayerInfo : AbstractLayerInfo
        {
            public string excludeLayerName { get; private set; }

            public IReadOnlyList<string> ExcludeLayerBrains => brainNames.AsReadOnly();
            public IReadOnlyList<WildSpawnType> ExcludeLayerRoles => roles.AsReadOnly();

            public ExcludeLayerInfo(string layerName, List<string> brains)
            {
                brainNames = brains;
                excludeLayerName = layerName;

                roles = AllWildSpawnTypes;
            }

            public ExcludeLayerInfo(string layerName, List<string> brains, List<WildSpawnType> roles)
                : this(layerName, brains)
            {
                base.roles = roles;
            }
        }

        internal class ExcludedLayerInfo
        {
            public BotOwner BotOwner { get; private set; }
            public AICoreLayer<BotLogicDecision> Layer { get; private set; }
            public string BrainName { get; private set; }
            public string LayerName { get; private set; }
            public int Index { get; private set; }
            public bool WasActive { get; private set; }

            public WildSpawnType Role => BotOwner.Profile.Info.Settings.Role;

            public ExcludedLayerInfo(BotOwner botOwner, AICoreLayer<BotLogicDecision> layer, string brainName, int index, bool wasActive)
            {
                BotOwner = botOwner;
                Layer = layer;
                BrainName = brainName;
                Index = index;
                WasActive = wasActive;

                LayerName = layer.Name();
            }
        }

        public static int AddCustomLayer(Type customLayerType, List<string> brainNames, int customLayerPriority, List<WildSpawnType> roles)
        {
            if (!typeof(CustomLayer).IsAssignableFrom(customLayerType))
            {
                throw new ArgumentException($"Custom layer type {customLayerType.FullName} must inherit CustomLayer");
            }

            if (brainNames.Count == 0)
            {
                throw new ArgumentException($"Custom layer type {customLayerType.FullName} must specify at least 1 brain to be added to");
            }

            int customLayerId = _currentLayerId++;
            Instance.CustomLayers.Add(customLayerId, new LayerInfo(customLayerType, brainNames, customLayerPriority, customLayerId, roles));
            return customLayerId;
        }

        public static int AddCustomLayer(Type customLayerType, List<string> brainNames, int customLayerPriority)
        {
            return AddCustomLayer(customLayerType, brainNames, customLayerPriority, AllWildSpawnTypes);
        }

        public static void AddCustomLayers(List<Type> customLayerTypes, List<string> brainNames, int customLayerPriority, List<WildSpawnType> roles)
        {
            customLayerTypes.ForEach(customLayerType => AddCustomLayer(customLayerType, brainNames, customLayerPriority, roles));
        }

        public static void AddCustomLayers(List<Type> customLayerTypes, List<string> brainNames, int customLayerPriority)
        {
            customLayerTypes.ForEach(customLayerType => AddCustomLayer(customLayerType, brainNames, customLayerPriority, AllWildSpawnTypes));
        }

        public static void RemoveLayer(string layerName, List<string> brainNames, List<WildSpawnType> roles)
        {
            // Dynamically create ExcludeLayers as needed to match the provided settings
            ExcludeLayerSplitter.SplitOrAddLayersForSettings(layerName, brainNames, roles);

            // Remove the layer for all bots that have already spawned
            foreach (ExcludeLayerInfo excludeLayer in Instance.ExcludeLayers)
            {
                if (!excludeLayer.HasOneOrMoreOfEachSetting(layerName, brainNames, roles))
                {
                    continue;
                }

                foreach (BotBrainState state in Instance.ActivatedBots.Values)
                {
                    if ((state.BotOwner == null) || state.BotOwner.IsDead)
                    {
                        continue;
                    }

                    state.BotOwner.RemoveLayerForBot(excludeLayer);
                }
            }
        }

        public static void RemoveLayer(string layerName, List<string> brainNames)
        {
            RemoveLayer(layerName, brainNames, AllWildSpawnTypes);
        }

        public static void RemoveLayers(List<string> layerNames, List<string> brainNames, List<WildSpawnType> roles)
        {
            layerNames.ForEach(layerName => RemoveLayer(layerName, brainNames, roles));
        }

        public static void RemoveLayers(List<string> layerNames, List<string> brainNames)
        {
            layerNames.ForEach(layerName => RemoveLayer(layerName, brainNames, AllWildSpawnTypes));
        }

        public static void RestoreLayer(string layerName, List<string> brainNames, List<WildSpawnType> roles)
        {
            // Dynamically create ExcludeLayers as needed to match the provided settings
            ExcludeLayerSplitter.SplitLayersForSettings(layerName, brainNames, roles);

            Instance.ExcludeLayers.RemoveAllWithOneOrMoreOfEachSetting(layerName, brainNames, roles);

            // Restore the layer for all applicable bots that have already spawned
            foreach (BotBrainState state in Instance.ActivatedBots.Values)
            {
                if ((state.BotOwner == null) || state.BotOwner.IsDead)
                {
                    continue;
                }

                if (!state.BotOwner.IsAffectedBySettings(brainNames, roles))
                {
                    continue;
                }

                state.BotOwner.RestoreLayerForBot(layerName);
            }
        }

        public static void RestoreLayer(string layerName, List<string> brainNames)
        {
            RestoreLayer(layerName, brainNames, AllWildSpawnTypes);
        }

        public static void RestoreLayers(List<string> layerNames, List<string> brainNames, List<WildSpawnType> roles)
        {
            layerNames.ForEach(layerName => RestoreLayer(layerName, brainNames, roles));
        }

        public static void RestoreLayers(List<string> layerNames, List<string> brainNames)
        {
            layerNames.ForEach(layerName => RestoreLayer(layerName, brainNames, AllWildSpawnTypes));
        }

        public static bool IsCustomLayerActive(BotOwner botOwner)
        {
            object activeLayer = GetActiveLayer(botOwner);
            if (activeLayer is CustomLayer)
            {
                return true;
            }

            return false;
        }

        public static string GetActiveLayerName(BotOwner botOwner)
        {
            return botOwner.Brain.ActiveLayerName();
        }

        /**
         * Return the currently active base layer, which will extend "AICoreLayer", or the active
         * CustomLayer if a custom layer is enabled
         **/
        public static object GetActiveLayer(BotOwner botOwner)
        {
            BaseBrain botBrainStrategy = botOwner?.Brain?.BaseBrain;
            if (botBrainStrategy == null)
            {
                return null;
            }

            AICoreLayer<BotLogicDecision> activeLayer = botBrainStrategy.CurLayer;
            CustomLayerWrapper customLayerWrapper = Instance.GetState(botOwner)?.FindLayer(activeLayer);
            if (customLayerWrapper != null)
            {
                return customLayerWrapper.CustomLayer();
            }

            return activeLayer;
        }

        /**
         * Return the current active logic instance, which will extend "BaseNodeClass", or the active
         * CustomLogic if a custom logic is enabled
         * Note: This is mostly here for BotDebug, please don't use this in plugins
         **/
        public static object GetActiveLogic(BotOwner botOwner)
        {
            var agent = botOwner?.Brain?.Agent;
            if (agent == null)
            {
                return null;
            }

            CustomLogicWrapper customLogicWrapper = Instance.GetState(botOwner)?.CurrentLogic();
            if (customLogicWrapper != null)
            {
                return customLogicWrapper.CustomLogic();
            }

            agent._nodesDictionary.TryGetValue(agent.LastResult().Action, out AICoreNode activeLogic);
            return activeLogic;
        }

        internal BotBrainState GetState(BotOwner botOwner)
        {
            ActivatedBots.TryGetValue(botOwner.ProfileId, out BotBrainState state);
            return state;
        }

        internal void OnBrainActivated(BotOwner botOwner)
        {
            BaseBrain brain = botOwner.Brain.BaseBrain;
            string profileId = botOwner.ProfileId;

            // Zone migration rebuilds the brain mid raid and activates the same bot again
            bool reactivated = ActivatedBots.TryGetValue(profileId, out BotBrainState previous);
            if (reactivated)
            {
                previous.Dispose();
                ExcludedLayers.RemoveAll(excluded => excluded.BotOwner == botOwner);
            }

            BotBrainState state = new BotBrainState(botOwner, brain);
            ActivatedBots[profileId] = state;

            foreach (LayerInfo layerInfo in CustomLayers.Values)
            {
                if (!layerInfo.AffectsBot(botOwner))
                {
                    continue;
                }

#if DEBUG
                BigBrainPlugin.BigBrainLogger.LogDebug($"  Injecting {layerInfo.customLayerType.Name}({layerInfo.customLayerId}) with priority {layerInfo.customLayerPriority}");
#endif
                state.AddLayer(layerInfo);
            }

            brain.OnLayerChangedTo += state.OnLayerChanged;
            botOwner.RemoveAllExcludedLayers();

            if (!reactivated)
            {
                botOwner.GetPlayer.OnPlayerDeadOrUnspawn += player => ActivatedBots.Remove(profileId);
            }
        }
    }
}
