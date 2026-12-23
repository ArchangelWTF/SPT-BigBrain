using DrakiaXYZ.BigBrain.Brains;
using EFT;
using Il2CppInterop.Runtime.Injection;
using System;

namespace DrakiaXYZ.BigBrain.Internal
{
    internal class CustomLayerWrapper : BaseLogicLayer
    {
        private static int _currentLogicId = BrainManager.START_LOGIC_ID;

        private readonly CustomLayer customLayer;
        private readonly BotBrainState state;
        private readonly AICoreActionEnd endAction = new AICoreActionEnd("Base logic", true);
        private readonly AICoreActionEnd continueAction = new AICoreActionEnd(null, false);

        public CustomLayerWrapper(IntPtr pointer) : base(pointer) { }

        public CustomLayerWrapper(Type customLayerType, BotBrainState state, int priority) : base(ClassInjector.DerivedConstructorPointer<CustomLayerWrapper>())
        {
            ClassInjector.DerivedConstructorBody(this);
            ClassInjector.InvokeBaseConstructor<BaseLogicLayer>(this, state.BotOwner, priority);
            this.state = state;
            customLayer = (CustomLayer)Activator.CreateInstance(customLayerType, new object[] { state.BotOwner, priority });
        }

        public override AICoreActionResult<BotLogicDecision, CoreActionResultParams> GetDecision()
        {
            CustomLayer.Action action = customLayer.GetNextAction();

            if (!typeof(CustomLogic).IsAssignableFrom(action.Type))
            {
                throw new ArgumentException($"Custom logic type {action.Type.FullName} must inherit CustomLogic");
            }

            customLayer.CurrentAction = action;

            if (!BrainManager.Instance.CustomLogics.TryGetValue(action.Type, out int logicId))
            {
                logicId = _currentLogicId++;
                BrainManager.Instance.CustomLogics.Add(action.Type, logicId);
                BrainManager.Instance.CustomLogicList.Add(action.Type);
            }

            BotLogicDecision decision = (BotLogicDecision)logicId;
            state.EnsureLogicNode(decision, action.Type);

            CoreActionResultParams data = action.Data == null ? null : new ActionDataCarrier(action.Data);
            return new AICoreActionResult<BotLogicDecision, CoreActionResultParams>(decision, action.Reason, data);
        }

        public override string Name()
        {
            return customLayer.GetName();
        }

        public override bool ShallUseNow()
        {
            return customLayer.IsActive();
        }

        public override AICoreActionEnd ShallEndCurrentDecision(AICoreActionResult<BotLogicDecision, CoreActionResultParams> curDecision)
        {
            // If this isn't a custom action, we want to end it (So we can take control)
            if ((int)curDecision.Action < BrainManager.START_LOGIC_ID)
            {
                customLayer.CurrentAction = null;
                return endAction;
            }

            // If the custom layer has a null action, we've switched between custom layers, so return that we're ending
            if (customLayer.CurrentAction == null)
            {
                return endAction;
            }

            if (customLayer.IsCurrentActionEnding())
            {
                StopCurrentLogic();
                return endAction;
            }

            return continueAction;
        }

        public void Start()
        {
            customLayer.Start();
        }

        public void Stop()
        {
            // We want to tell the current Logic to stop before we stop the layer
            StopCurrentLogic();
            customLayer.Stop();
        }

        private void StopCurrentLogic()
        {
            customLayer.CurrentAction = null;
            state.CurrentLogic()?.Stop();
        }

        internal CustomLayer CustomLayer()
        {
            return customLayer;
        }
    }
}
