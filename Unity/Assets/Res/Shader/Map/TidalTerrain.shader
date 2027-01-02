Shader "Game/Map/TidalTerrain"
{
    Properties
    {
        [PerRendererData] _MainTex ("Terrain", 2D) = "white" {}
        _Grain ("Paper", 2D) = "gray" {}
        _Ecology ("Ecology", Float) = 0
        _Detail ("Detail", Float) = 1
        _Climate ("Snow, wetness, season, cloud", Vector) = (0,0,0,0)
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
            float4 _Climate;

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
                float2 center = (floor(i.uv * _MainTex_TexelSize.zw) + .5) * stepUV;
                int zone = min(10, (int)round(tex2Dlod(_MainTex, float4(center,0,0)).a * 255));
                float2 world = (i.uv - .5) * _MainTex_TexelSize.zw * 5.0 * _Grain_TexelSize.xy;
                if (_Ecology > .5)
                {
                    // 在格心读取，双线性插值不能参与生态编号的解码。
                    color = lerp(color, _Zones[zone].rgb, .81h);
                }
                else if (_Climate.z > .5)
                {
                    half land = smoothstep(5.1h, 5.9h, tex2D(_MainTex, i.uv).a * 255.0h);
                    half winter = 1.0h - saturate(abs(_Climate.z - 2.0h));
                    half spring = 1.0h - saturate(abs(_Climate.z - 3.0h));
                    half summer = 1.0h - saturate(abs(_Climate.z - 4.0h));
                    color *= lerp(half3(1,1,1), half3(.86h,.96h,1.02h), winter * land * .38h);
                    color *= lerp(half3(1,1,1), half3(.89h,1.03h,.88h), spring * land * .43h);
                    color *= lerp(half3(1,1,1), half3(1.04h,.96h,.83h), summer * land * .28h);
                    color *= 1.0h - _Climate.y * land * .14h;
                    half grain = tex2D(_Grain, world / float2(.72h,-.63h)).r;
                    half cover = smoothstep(.67h - _Climate.x * .57h, .85h - _Climate.x * .57h, grain);
                    half shade = dot(baseColor, half3(.2h,.6h,.2h));
                    half3 snow = lerp(half3(.72h,.84h,.88h), half3(.94h,.97h,.96h), shade);
                    color = lerp(color, snow, cover * land * saturate(_Climate.x * 2.2h));
                }
                if (_Detail > .5)
                {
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
