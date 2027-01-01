using UnityEngine;

namespace ET.Client
{
    public struct TidalSprite
    {
        // UV 以 Unity 左下为原点，尺寸和锚点以原始画布左上为原点。
        public Vector4 UV;
        public float Left;
        public float Top;
        public float Width;
        public float Height;
    }
}
