Shader "Game/Map/TidalLighting"
{
    Properties
    {
        [PerRendererData] _MainTex ("Local illumination", 2D) = "black" {}
        _Sun ("Ambient light and local strength", Vector) = (1,1,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        ColorMask RGB
        Blend DstColor Zero
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Sun;

            struct Interpolators
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Interpolators vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Interpolators o;
                o.vertex = UnityObjectToClipPos(position);
                o.uv = uv;
                return o;
            }

            half4 frag(Interpolators i) : SV_Target
            {
                // 整个世界和降水只合成一次。无环境光且无局部光时，乘数严格为零。
                half3 irradiance = saturate(_Sun.rgb + tex2D(_MainTex, i.uv).rgb * _Sun.a);
                #if defined(UNITY_COLORSPACE_GAMMA)
                irradiance = LinearToGammaSpace(irradiance);
                #endif
                return half4(irradiance, 1);
            }
            ENDCG
        }
    }
}
