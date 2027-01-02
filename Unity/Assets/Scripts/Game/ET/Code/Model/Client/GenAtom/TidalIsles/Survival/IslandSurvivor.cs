using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Client
{
    [EnableClass]
    public sealed class IslandSurvivor
    {
        public const string TorchId = "torch";
        public string StowedHand;
        public DRIslandHero Hero;
        public IslandSite Site;
        public IslandClimate Climate;
        public bool Survival;
        public float Health;
        public float Hunger;
        public float Sanity;
        public float Age;
        public float2 Position;
        public int Facing = 1;

        public readonly IslandOutfit Worn = new IslandOutfit();
        public readonly Dictionary<string, int> Counts = new Dictionary<string, int>();
        public readonly Dictionary<string, float> Durability = new Dictionary<string, float>();
        public readonly Dictionary<int, float> Harvested = new Dictionary<int, float>();
        public readonly List<int> Renewed = new List<int>();

        public float2 Destination;
        public bool Moving;
        public int Target = -1;
        public float WorkTime;
        public float ActionTime;
        public string ActionItem;
        public float Stride;
        public IslandPose Pose;
    }
}
