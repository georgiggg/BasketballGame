Shader "And1/Rooftop Facade"
{
    Properties
    {
        _Masonry ("Masonry", Color) = (0.28, 0.31, 0.42, 1)
        _Shade ("Shade", Color) = (0.14, 0.17, 0.28, 1)
        _Glass ("Glass", Color) = (0.34, 0.42, 0.57, 1)
        _LitWindow ("Lit Window", Color) = (1, 0.67, 0.4, 1)
        _Bay ("Window Spacing", Vector) = (1.75, 2.65, 0.56, 0.58)
        _Seed ("Variation", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Facade"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Masonry;
                float4 _Shade;
                float4 _Glass;
                float4 _LitWindow;
                float4 _Bay;
                float _Seed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            float Variation(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float sun = saturate(dot(normal, GetMainLight().direction));
                float3 masonry = lerp(_Shade.rgb, _Masonry.rgb, 0.55 + sun * 0.45);
                if (abs(normal.y) > 0.5)
                {
                    return float4(MixFog(masonry * 0.76, input.fog), 1);
                }

                float along = abs(normal.x) > 0.5 ? input.positionWS.z : input.positionWS.x;
                float2 coordinates = float2(along + _Seed * 5.47, input.positionWS.y + 0.3) / _Bay.xy;
                float2 interior = frac(coordinates) - float2(0.5, 0.55);
                float2 edges = _Bay.zw * 0.5 - abs(interior);
                float2 filterWidth = max(fwidth(coordinates), 0.002);
                float2 windowEdge = smoothstep(-filterWidth, filterWidth, edges);
                float windowMask = windowEdge.x * windowEdge.y;
                float sill = 1 - smoothstep(0.015, 0.025 + filterWidth.y, abs(frac(coordinates.y) - 0.22));
                float floorBand = 1 - smoothstep(0.015, 0.055 + filterWidth.y, frac(coordinates.y));
                masonry *= 1 + sill * 0.13 - floorBand * 0.17;

                float3 window = _Glass.rgb * (0.5 + frac(coordinates.y) * 0.4) + _Masonry.rgb * 0.12;
                float buildingOffset = dot(TransformObjectToWorld(float3(0, 0, 0)).xz, float2(0.71, 0.93));
                float occupied = step(0.83, Variation(floor(coordinates) + _Seed + buildingOffset));
                float mullion = smoothstep(0.009, 0.02 + filterWidth.x, abs(interior.x));
                window = lerp(window, _LitWindow.rgb * (0.64 + frac(coordinates.y) * 0.23), occupied);
                window *= 0.78 + mullion * 0.22;
                return float4(MixFog(lerp(masonry, window, windowMask), input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
