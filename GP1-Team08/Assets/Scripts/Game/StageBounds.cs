using System;
using Attributes;
using UnityEngine;

namespace Game
{
    [Serializable]
    public struct StageBounds
    {
        [field: MinVector(1f)] [field: SerializeField] public Vector2 Scale { get; private set; }
        [field: SerializeField] public float FloorHeight { get; private set; }
        [field: Min(0f)] [field: SerializeField] public float InnerMargin { get; private set; }
        [field: Min(0f)] [field: SerializeField] public float OuterMargin { get; private set; }
    }
}