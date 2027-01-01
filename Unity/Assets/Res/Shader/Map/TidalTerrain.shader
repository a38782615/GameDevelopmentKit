Shader "Game/Map/TidalTerrain"
{
    Properties
    {
        [PerRendererData] _MainTex ("Terrain", 2D) = "white" {}
        _Grain ("Paper", 2D) = "gray" {}
        _Ecology ("Ecology", Float) = 0
        _Detail ("Detail", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Grain;
            float4 _MainTex_TexelSize, _Grain_TexelSize;
            float4 _Zones[11];
            float _Ecology, _Detail;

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

            half3 SoftLight(half3 color, half3 grain, half weight)
            {
                half3 bright = sqrt(max(color, 0.0h)) - color;
                half3 dark = color * (1.0h - color);
                return color + weight * (2.0h * grain - 1.0h) * lerp(dark, bright, step(.5h, grain));
            }

            half4 frag(Interpolators i) : SV_Target
            {
                // 生成器以 sRGB 数值填充线性 RGBA32，红绿蓝为纸面颜色，透明通道为生态编号。
                float2 stepUV = _MainTex_TexelSize.xy;
                float2 d = stepUV * 3.3;
                half3 baseColor = tex2D(_MainTex, i.uv).rgb;
                half3 nearColor = tex2D(_MainTex, i.uv + d).rgb + tex2D(_MainTex, i.uv - d).rgb
                    + tex2D(_MainTex, i.uv + float2(d.x,-d.y)).rgb
                    + tex2D(_MainTex, i.uv + float2(-d.x,d.y)).rgb;
                half3 color = baseColor * .58h + nearColor * .105h;
                if (_Ecology > .5)
                {
                    // 在格心读取，双线性插值不能参与生态编号的解码。
                    float2 center = (floor(i.uv * _MainTex_TexelSize.zw) + .5) * stepUV;
                    int zone = min(10, (int)round(tex2Dlod(_MainTex, float4(center,0,0)).a * 255));
                    color = lerp(color, _Zones[zone].rgb, .81h);
                }
                if (_Detail > .5)
                {
                    float2 world = (i.uv - .5) * _MainTex_TexelSize.zw * 5.0 * _Grain_TexelSize.xy;
                    color = SoftLight(color, tex2D(_Grain, world / float2(1.22,-1.07)).rgb, .24h);
                    color = SoftLight(color, tex2D(_Grain, world / float2(-.6222,-.6634)).rgb, .21h);
                }
                float2 distance = min(i.uv, 1.0 - i.uv) * _MainTex_TexelSize.zw;
                color = lerp(half3(.129h,.31h,.361h), color, saturate(min(distance.x, distance.y) / 36.0));
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = GammaToLinearSpace(color);
                #endif
                return half4(color,1);
            }
            ENDCG
        }
    }
}
