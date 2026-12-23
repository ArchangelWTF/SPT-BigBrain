using DrakiaXYZ.BigBrain.Brains;
using EFT;
using System;
using System.Collections.Generic;

namespace DrakiaXYZ.BigBrain.Internal
{
    internal static class BrainHelpers
    {
        internal static void RemoveAllExcludedLayers(this BotOwner botOwner)
        {
            if (botOwner == null)
            {
                throw new ArgumentNullException(nameof(botOwner));
            }

            foreach (BrainManager.ExcludeLayerInfo excludeLayer in BrainManager.Instance.ExcludeLayers)
            {
                botOwner.RemoveLayerForBot(excludeLayer);
            }
        }

        internal static void RemoveLayerForBot(this BotOwner botOwner, BrainManager.ExcludeLayerInfo excludeLayer)
        {
            if (botOwner == null)
            {
                throw new ArgumentNullException(nameof(botOwner));
            }

            if (excludeLayer == null)
            {
                throw new ArgumentNullException(nameof(excludeLayer));
            }

            if (!excludeLayer.AffectsBot(botOwner))
            {
                return;
            }    

            botOwner.RemoveLayerForBot(excludeLayer.excludeLayerName);
        }

        internal static void RemoveLayerForBot(this BotOwner botOwner, string layerName)
        {
            if (botOwner == null)
            {
                throw new ArgumentNullException(nameof(botOwner));
            }

            if (layerName == null)
            {
                throw new ArgumentNullException(nameof(layerName));
            }

            // Get all brain layers the bot currently has
            var botBrainLayerDictionary = botOwner.Brain.BaseBrain._layers;

            // A brain can hold several layers with the same name
            List<int> layerIndexesToRemove = new List<int>();

            foreach (int index in botBrainLayerDictionary.Keys)
            {
                if (botBrainLayerDictionary[index].Name() != layerName)
                {
                    continue;
                }

#if DEBUG
                BigBrainPlugin.BigBrainLogger.LogDebug($"Removing {layerName} from {botOwner.name} ({botOwner.Brain.BaseBrain.ShortName()}, {botOwner.Profile.Info.Settings.Role})");
#endif

                // Remove the brain layer from the bot's brain
                layerIndexesToRemove.Add(index);
                bool wasActive = botOwner.Brain.BaseBrain.IsLayerActive(botBrainLayerDictionary[index]);
                botOwner.Brain.BaseBrain.DeactivateLayer(index);
                
                // Ensure there is no longer a brain layer of the same type in the bot's brain
                if (botOwner.Brain.BaseBrain.IsLayerActive(botBrainLayerDictionary[index]))
                {
                    throw new InvalidOperationException($"Could not remove brain layer '{layerName}' from {botOwner.name}");
                }

                // Cache the removed layer so it can be restored later if needed
                BrainManager.Instance.ExcludedLayers.Add(new BrainManager.ExcludedLayerInfo(botOwner, botBrainLayerDictionary[index], botOwner.Brain.BaseBrain.ShortName(), index, wasActive));
            }

            // DeactivateLayer keeps the layers in the dictionary
            foreach (int index in layerIndexesToRemove)
            {
                botBrainLayerDictionary.Remove(index);
            }
        }

        internal static void RestoreLayerForBot(this BotOwner botOwner, string layerName)
        {
            if (botOwner == null)
            {
                throw new ArgumentNullException(nameof(botOwner));
            }

            if (layerName == null)
            {
                throw new ArgumentNullException(nameof(layerName));
            }

            // Get all brain layers the bot currently has
            var botBrainLayerDictionary = botOwner.Brain.BaseBrain._layers;

            List<BrainManager.ExcludedLayerInfo> restoredLayers = new List<BrainManager.ExcludedLayerInfo>();

            foreach (BrainManager.ExcludedLayerInfo excludedLayer in BrainManager.Instance.ExcludedLayers)
            {
                if ((excludedLayer.BotOwner != botOwner) || (excludedLayer.LayerName != layerName))
                {
                    continue;
                }

#if DEBUG
                BigBrainPlugin.BigBrainLogger.LogDebug($"Restoring {layerName} to {botOwner.name} ({botOwner.Brain.BaseBrain.ShortName()}, {botOwner.Profile.Info.Settings.Role})");
#endif

                // Ensure the brain-layer index doesn't already exist in the bot's brain
                if (botBrainLayerDictionary.ContainsKey(excludedLayer.Index))
                {
                    throw new InvalidOperationException($"Cannot restore '{excludedLayer.LayerName}' for {botOwner.name}. Index already exists in bot brain.");
                }

                // Add the brain layer back to the bot's brain
                if (!botOwner.Brain.BaseBrain.TryAddLayer(excludedLayer.Index, excludedLayer.Layer, excludedLayer.WasActive))
                {
                    throw new InvalidOperationException($"Cannot restore '{excludedLayer.LayerName}' for {botOwner.name}. Failed to add layer.");
                }

                restoredLayers.Add(excludedLayer);
            }

            // After a brain layer has been restored, the cached version of it can be removed
            foreach (BrainManager.ExcludedLayerInfo restoredLayer in restoredLayers)
            {
                BrainManager.Instance.ExcludedLayers.Remove(restoredLayer);
            }
        }
    }
}
