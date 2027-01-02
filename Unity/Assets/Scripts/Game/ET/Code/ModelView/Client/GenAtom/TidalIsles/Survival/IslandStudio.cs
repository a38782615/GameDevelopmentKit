using System.Collections.Generic;

namespace ET.Client
{
    [EnableClass]
    public sealed class IslandStudio
    {
        public readonly Dictionary<string, TidalSprite> Art = new Dictionary<string, TidalSprite>();
        public readonly TidalSprite[] Flames = new TidalSprite[8];
        public IslandGlowArt Glow;
        public readonly Dictionary<string, IslandRig> Rigs = new Dictionary<string, IslandRig>();
        public readonly IslandOutfit Costume = new IslandOutfit();
        public DRIslandHero Hero;
        public DRIslandItem Selected;
        public int Animal = -1;
        public int SpeedIndex = 1;
        public int Facing = 1;
        public IslandPose Pose;
        public IslandWildlifePose WildlifePose;
        public float Clock;
        public bool Frozen;
        public bool ConfirmStart;
        public bool OpenOnLoad;
        public bool DragTimeline;
        public UnityEngine.Rect Timeline;
        public string Message;
    }
}
