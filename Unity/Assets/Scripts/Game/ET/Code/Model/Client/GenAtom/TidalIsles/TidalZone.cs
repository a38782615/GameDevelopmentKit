namespace ET.Client
{
    [System.Serializable]
    public struct TidalZone
    {
        public string Name;
        public string Color;
        public string Description;
        public int[] Palette;
        public int[] Tint;
        public int Step;
        public double Probability;
        public TidalWeight[] Weights;
    }
}
