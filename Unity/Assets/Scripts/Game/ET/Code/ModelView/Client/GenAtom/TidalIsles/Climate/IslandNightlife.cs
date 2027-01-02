using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace ET.Client
{
    [EnableClass]
    public sealed class IslandNightlife
    {
        public const int MaxFlies = 72;
        public readonly List<IslandFirefly> Flies = new List<IslandFirefly>(MaxFlies);
        // XY 为伞盖中心，Z 是半径，W 为亮度。
        public readonly List<float4> Jellies = new List<float4>(48);
        public IslandGlowArt Art;
        public Mesh Mesh;
        public int MeshUpdates;
    }
}
