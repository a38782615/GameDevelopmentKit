Shader "Game/Map/TidalLightSource"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Clock;

            struct Interpolators
            {
                float4 vertex : SV_POSITION;
                float3 offset : TEXCOORD0;
                half4 light : COLOR0;
            };

            Interpolators vert(float4 position : POSITION, float3 uv : TEXCOORD0, half4 color : COLOR)
            {
                Interpolators o;
                // 网格使用从左上角开始的归一化视口坐标，与 Canvas 四边形 UV 保持一致。
                o.vertex = float4(position.xy * 2 - 1, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.vertex.y = -o.vertex.y;
                #endif
                float t = _Clock + position.z;
                float pulse = position.z < 0 ? sin(t * 3) * .008 :
                    sin(t * 7) * .021 + sin(t * 13.3) * .016 + sin(t * 23.7) * .01;
                o.offset = float3(uv.xy / (1 + pulse), uv.z);
                o.light = half4(color.rgb, .95h + pulse);
                return o;
            }

            half4 frag(Interpolators i) : SV_Target
            {
                half r = length(i.offset.xy);
                half falloff = 1 - smoothstep(.045h, 1.0h, r);
                // 被墙截短的光束在墙面上柔和收束，远离墙壁时保留原本的径向衰减。
                falloff *= 1 - smoothstep(.70h, 1.0h, i.offset.z);
                half3 tint = lerp(half3(1,.95,.78), i.light.rgb, smoothstep(.03h,.66h,r));
                return half4(tint * (falloff * falloff * i.light.a * 1.12h), 1);
            }
            ENDCG
        }
    }
}
