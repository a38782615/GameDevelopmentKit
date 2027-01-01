namespace ET.Client
{
    [System.Serializable, EnableClass]
    public sealed class TidalConfig
    {
        public TidalZone[] Zones;
        public TidalRecipe[] Recipes;
        public TidalSpecies[] Species;
        public TidalFrame[] Frames;
    }
}
