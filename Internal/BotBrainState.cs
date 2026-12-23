using DrakiaXYZ.BigBrain.Brains;
using EFT;
using System;
using System.Collections.Generic;

namespace DrakiaXYZ.BigBrain.Internal
{
    // Zone migration rebuilds the brain mid raid, so each activation gets a new state
    internal class BotBrainState
    {
        internal BotOwner BotOwner { get; }
        internal BaseBrain Brain { get; }
        internal List<CustomLayerWrapper> Layers { get; } = new List<CustomLayerWrapper>();

        private readonly Dictionary<BotLogicDecision, CustomLogicWrapper> logics = new Dictionary<BotLogicDecision, CustomLogicWrapper>();

        private CustomLayerWrapper activeLayer;

        internal BotBrainState(BotOwner botOwner, BaseBrain brain)
        {
            BotOwner = botOwner;
            Brain = brain;
        }

        internal void AddLayer(BrainManager.LayerInfo layerInfo)
        {
            CustomLayerWrapper wrapper = new CustomLayerWrapper(layerInfo.customLayerType, this, layerInfo.customLayerPriority);
            if (!Brain.TryAddLayer(layerInfo.customLayerId, wrapper, true))
            {
                throw new InvalidOperationException($"Could not add {wrapper.Name()}({layerInfo.customLayerId}) to {BotOwner.name}");
            }

            Layers.Add(wrapper);
            BotOwner.Brain.Agent.AddLayer(layerInfo.customLayerId, wrapper.Name(), layerInfo.customLayerPriority);
            BotOwner.Brain.Agent.ActivateLayer(wrapper.Name());

            // The game only puts a new layer ahead of strictly lower priorities. Custom layers also go ahead of equal ones
            var activeLayers = Brain._activeLayers;
            for (int i = 0; i < activeLayers.Count; i++)
            {
                if (activeLayers[i].Pointer == wrapper.Pointer)
                {
                    activeLayers.RemoveAt(i);
                    break;
                }
            }

            for (int i = 0; i < activeLayers.Count; i++)
            {
                if (layerInfo.customLayerPriority >= activeLayers[i].Priority)
                {
                    activeLayers.Insert(i, wrapper);
                    return;
                }
            }

            activeLayers.Add(wrapper);
        }

        internal void EnsureLogicNode(BotLogicDecision decision, Type logicType)
        {
            if (logics.ContainsKey(decision))
            {
                return;
            }

            CustomLogicWrapper wrapper = new CustomLogicWrapper(logicType, BotOwner);
            logics.Add(decision, wrapper);
            // Without a node here the agent falls back to the brain's lazy getter
            BotOwner.Brain.Agent._nodesDictionary[decision] = wrapper;
        }

        internal CustomLogicWrapper CurrentLogic()
        {
            var agent = BotOwner.Brain?.Agent;
            if (agent == null)
            {
                return null;
            }

            logics.TryGetValue(agent.LastResult().Action, out CustomLogicWrapper logic);
            return logic;
        }

        internal CustomLayerWrapper FindLayer(AICoreLayer<BotLogicDecision> layer)
        {
            if (layer == null)
            {
                return null;
            }

            foreach (CustomLayerWrapper wrapper in Layers)
            {
                if (wrapper.Pointer == layer.Pointer)
                {
                    return wrapper;
                }
            }

            return null;
        }

        internal void OnLayerChanged(AICoreLayer<BotLogicDecision> layer)
        {
            CustomLayerWrapper next = FindLayer(layer);
            if (activeLayer != null && activeLayer != next)
            {
                activeLayer.Stop();
            }

            activeLayer = next;
            activeLayer?.Start();
        }

        internal void Dispose()
        {
            activeLayer?.Stop();
            activeLayer = null;
        }
    }
}
