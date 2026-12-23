using DrakiaXYZ.BigBrain.Brains;
using EFT;
using Il2CppInterop.Runtime.Injection;
using System;

namespace DrakiaXYZ.BigBrain.Internal
{
    // Derives from AICoreNode because the generic body of MoveNode is shared by every node type
    internal class CustomLogicWrapper : AICoreNode
    {
        private readonly CustomLogic customLogic;

        private bool started;

        public CustomLogicWrapper(IntPtr pointer) : base(pointer) { }

        public CustomLogicWrapper(Type logicType, BotOwner bot) : base(ClassInjector.DerivedConstructorPointer<CustomLogicWrapper>())
        {
            ClassInjector.DerivedConstructorBody(this);
            ClassInjector.InvokeBaseConstructor<AICoreNode>(this);
            customLogic = (CustomLogic)Activator.CreateInstance(logicType, new object[] { bot });
        }

        public override void UpdateNodeByMain(CoreActionResultParams lastResultData)
        {
            if (!started)
            {
                started = true;
                customLogic.Start();
            }

            customLogic.Update(ActionDataCarrier.Unwrap(lastResultData));
        }

        public void Stop()
        {
            if (!started)
            {
                return;
            }

            started = false;
            customLogic.Stop();
        }

        internal CustomLogic CustomLogic()
        {
            return customLogic;
        }
    }
}
