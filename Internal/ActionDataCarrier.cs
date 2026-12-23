using DrakiaXYZ.BigBrain.Brains;
using Il2CppInterop.Runtime.Injection;
using System;

namespace DrakiaXYZ.BigBrain.Internal
{
    // The agent only accepts il2cpp result params, so this carries a layer's managed action data through it
    internal class ActionDataCarrier : CoreActionResultParams
    {
        internal CustomLayer.ActionData Data { get; private set; }

        public ActionDataCarrier(IntPtr pointer) : base(pointer) { }

        public ActionDataCarrier(CustomLayer.ActionData data) : base(ClassInjector.DerivedConstructorPointer<ActionDataCarrier>())
        {
            ClassInjector.DerivedConstructorBody(this);
            ClassInjector.InvokeBaseConstructor<CoreActionResultParams>(this);
            Data = data;
        }

        internal static CustomLayer.ActionData Unwrap(CoreActionResultParams data)
        {
            // Params from a vanilla node can arrive before any carrier exists, and TryCast throws on a type il2cpp does not know yet
            if (data == null || !ClassInjector.IsTypeRegisteredInIl2Cpp<ActionDataCarrier>())
            {
                return null;
            }

            return data.TryCast<ActionDataCarrier>()?.Data;
        }
    }
}
