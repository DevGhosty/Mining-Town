Shader "Mining Town/Pixel Landscape"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {}
        _TrailTex ("Worn trail", 2D) = "white" {}
        _RoadMask ("Road footprints", 2D) = "black" {}
        _MapArea ("Map coordinate transform", Vector) = (0,0,1,1)
        _PaintPaths ("Blend paths into soil", Float) = 0
        _Color ("Tint", Color) = (1,1,1,1)
        _TileSize ("World units per tile", Float) = 8
        _EdgeWidth ("Irregular edge in world units", Float) = 0
        _Stream ("Flow and shoreline", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest-20" "RenderType"="TransparentCutout" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _TrailTex, _RoadMask;
            float4 _MapArea;
            float _PaintPaths;
            fixed4 _Color;
            float _TileSize, _EdgeWidth, _Stream;
            struct Layout
            {
                float4 clipPosition : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 localXZ : TEXCOORD1;
                float2 dimensions : TEXCOORD2;
                float3 normal : TEXCOORD3;
            };
            Layout vert(appdata_base v)
            {
                Layout o;
                o.clipPosition = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.localXZ = v.vertex.xz;
                o.dimensions = float2(length(mul((float3x3)unity_ObjectToWorld, float3(1,0,0))),
                                      length(mul((float3x3)unity_ObjectToWorld, float3(0,0,1))));
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag(Layout i) : SV_Target
            {
                float2 p = floor(i.world.xz * 16.0) / 16.0;
                float wave = sin(p.x * 1.07 + p.y * .8) * .14 + sin(p.y * 2.71 - p.x * .97) * .13;
                float chip = frac(sin(dot(floor(p * 4.0), float2(17.13, 43.73))) * 3171.31);
                float2 boundary = (.5 - abs(i.localXZ)) * i.dimensions;
                float edge = min(boundary.x, boundary.y);
                if (_EdgeWidth > 0) clip(edge - _EdgeWidth * (.42 + wave + chip * .48));
                float2 uv = i.world.xz;
                if (abs(i.normal.y) < .45)
                    uv = abs(i.normal.z) > .5 ? i.world.xy : i.world.zy;
                fixed3 color = tex2D(_MainTex, uv / _TileSize).rgb;
                color *= _Color.rgb;
                if (_PaintPaths > .5)
                {
                    float2 maskUV = (p - _MapArea.xy) * _MapArea.zw;
                    float footprint = tex2D(_RoadMask, maskUV).r;
                    float inside = step(0,min(maskUV.x,maskUV.y)) * step(max(maskUV.x,maskUV.y),1);
                    float wear = saturate((footprint + wave*.48 + (chip-.5)*.26 - .15)*1.4) * inside;
                    wear = floor(wear * 8.0 + .5) / 8.0;
                    fixed3 dirt = tex2D(_TrailTex, i.world.xz / 8.0).rgb;
                    color = lerp(color,dirt,wear);
                }
                float shade = sin(p.x * .37 + p.y * .24) + sin(p.y * .64 - p.x * .15);
                color *= (1.0 + floor(shade * 2.0) * .017);
                if (_Stream > .5)
                {
                    float tick = floor(_Time.y * 3.0) / 3.0;
                    fixed3 current = tex2D(_MainTex, (uv + float2(tick * .29, .17)) / _TileSize).rgb;
                    color = lerp(color, current, .32);
                    float bank = boundary.y + wave * .62 + chip * .11;
                    clip(bank - .035);
                    if (bank < .18 + chip*.08) color = lerp(color, fixed3(.56,.57,.47), .69);
                    else if (bank < .39) color = lerp(color, fixed3(.65,.75,.69), .41);
                    else if (bank < .74) color = lerp(color, fixed3(.31,.47,.45), .26);
                }
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
