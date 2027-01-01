namespace ET.Client
{
    [System.Serializable]
    public struct TidalWeight
    {
        public string Id;
        public double Weight;
        [System.NonSerialized] public TidalKind Kind;
    }
}
