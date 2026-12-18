using UnityEngine;

namespace Attributes
{
    public class MinVectorAttribute : PropertyAttribute
    {
        public readonly float Min;
        
        public MinVectorAttribute(float min)
        {
            Min = min;
        }
    }
}