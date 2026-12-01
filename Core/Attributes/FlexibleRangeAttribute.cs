using System;

namespace AbeAttributes
{
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class FlexibleRangeAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;

        public float MinValue { get; }
        public float MaxValue { get; }
        public string MinValueMember { get; }
        public string MaxValueMember { get; }

        public bool UsesDynamicMin => !string.IsNullOrEmpty(MinValueMember);
        public bool UsesDynamicMax => !string.IsNullOrEmpty(MaxValueMember);

        public FlexibleRangeAttribute(float minValue, float maxValue)
        {
            MinValue = minValue;
            MaxValue = maxValue;
        }

        public FlexibleRangeAttribute(float minValue, string maxValueMember)
        {
            MinValue = minValue;
            MaxValueMember = maxValueMember;
        }

        public FlexibleRangeAttribute(string minValueMember, float maxValue)
        {
            MinValueMember = minValueMember;
            MaxValue = maxValue;
        }

        public FlexibleRangeAttribute(string minValueMember, string maxValueMember)
        {
            MinValueMember = minValueMember;
            MaxValueMember = maxValueMember;
        }
    }
}
