using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace ET.Client
{
    [EnableClass]
    public sealed class IslandLightMap
    {
        public const int Rays = 256;
        public const float Height = 26;
        public readonly IslandNightlife Wildlife = new IslandNightlife();
        public readonly float2[] Directions = new float2[Rays];
        // XY 为落脚点，Z 是半径，W 为火焰相位，负值表示稳定的提灯。
        public readonly List<float4> Emitters = new List<float4>(8);
        public float4 Viewport;
        public int Revision = -1;
        public int MeshUpdates;
        public int CachedSources;
        public bool Dirty;
        public bool Blackout;
        public readonly List<Vector3> Vertices = new List<Vector3>(1024);
        public readonly List<Vector3> Coordinates = new List<Vector3>(1024);
        public readonly List<Color32> Colors = new List<Color32>(1024);
        public readonly List<int> Triangles = new List<int>(3072);
        public Material Source;
        public RenderTexture Mask;
        public CommandBuffer Commands;
        public Mesh Mesh;
        public int Sources;
    }
}
