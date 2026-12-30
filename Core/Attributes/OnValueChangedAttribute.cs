using System;

namespace AbeAttributes
{
    /// <summary>
    /// Calls a method after the value is edited in the Inspector. The method can have no
    /// parameters, or one parameter that receives the new value.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true, Inherited = true)]
    public class OnValueChangedAttribute : AbeAttribute
    {
        public string CallbackName { get; private set; }

        public OnValueChangedAttribute(string callbackName)
        {
            CallbackName = callbackName;
        }
    }
}
