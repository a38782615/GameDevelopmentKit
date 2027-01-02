using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace ET.Client
{
    [EnableClass]
    public sealed class IslandController
    {
        public bool Survival;
        public bool ShowStick = true;
        public bool Holding;
        public Vector2 Stick;
        public float2 Move;
        public bool Run;
        public int NearDoor = -1;
        public int NearFire = -1;
        public int OverDoor = -1;
        public int Inside;
        public bool Building;
        public bool Drawing;
        public bool FixedPreview;
        public int Preview = -1;
        public int Rotation;
        public IslandTool Tool;
        public readonly IslandPlan Plan = new IslandPlan();
        public readonly List<int> VisibleBlocks = new List<int>(64);
    }
}
