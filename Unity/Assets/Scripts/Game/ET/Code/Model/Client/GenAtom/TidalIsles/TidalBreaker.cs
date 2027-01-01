using Unity.Mathematics;

namespace ET.Client
{
    public struct TidalBreaker
    {
        // 浪段首尾交叠，沿采样点的朝海法线推进。
        public float4[] Points;
        public float Phase;
        public float Offset;
    }
}
