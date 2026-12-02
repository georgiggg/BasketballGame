Shader "And1/SpaceSkybox"
{
    Properties
    {
        _SpaceColor ("Space Color", Color) = (0.02, 0.015, 0.05, 1)
        _NebulaColor1 ("Nebula Color 1", Color) = (0.45, 0.12, 0.55, 1)
        _NebulaColor2 ("Nebula Color 2", Color) = (0.08, 0.3, 0.6, 1)
        _NebulaScale ("Nebula Scale", Float) = 2.2
        _NebulaStrength ("Nebula Strength", Range(0, 1)) = 0.55
        _StarDensity ("Star Density", Float) = 420
        _StarAmount ("Star Amount", Range(0, 0.05)) = 0.012
        _TwinkleSpeed ("Twinkle Speed", Float) = 3
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _SpaceColor;
            float4 _NebulaColor1;
            float4 _NebulaColor2;
            float _NebulaScale;
            float _NebulaStrength;
            float _StarDensity;
            float _StarAmount;
            float _TwinkleSpeed;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            float Random(float3 cell)
            {
                return frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
            }

            // smooth noise: random values at the corners of a grid cell, blended in between
            float Noise(float3 p)
            {
                float3 cell = floor(p);
                float3 f = smoothstep(0, 1, frac(p));
                float bottom = lerp(lerp(Random(cell), Random(cell + float3(1, 0, 0)), f.x),
                                    lerp(Random(cell + float3(0, 1, 0)), Random(cell + float3(1, 1, 0)), f.x), f.y);
                float top = lerp(lerp(Random(cell + float3(0, 0, 1)), Random(cell + float3(1, 0, 1)), f.x),
                                 lerp(Random(cell + float3(0, 1, 1)), Random(cell + float3(1, 1, 1)), f.x), f.y);
                return lerp(bottom, top, f.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.direction);
                float3 color = _SpaceColor.rgb;

                // nebula: two layers of noise, big clouds plus smaller detail
                float cloud = Noise(dir * _NebulaScale) * 0.65 + Noise(dir * _NebulaScale * 3) * 0.35;
                float mix = Noise(dir * _NebulaScale * 0.7 + 11);
                float3 nebula = lerp(_NebulaColor1.rgb, _NebulaColor2.rgb, mix);
                color += nebula * smoothstep(0.45, 0.85, cloud) * _NebulaStrength;

                // stars: same trick as the night sky, but everywhere, and they twinkle
                float3 cell = floor(dir * _StarDensity);
                float random = Random(cell);
                float star = step(1 - _StarAmount, random);
                float twinkle = 0.6 + 0.4 * sin(_Time.y * _TwinkleSpeed + random * 80);
                color += star * twinkle * 1.5;

                // a few big bright stars, drawn as round dots in the middle of bigger cells
                float3 bigPosition = dir * _StarDensity * 0.3;
                float bigStar = step(0.997, Random(floor(bigPosition) + 3));
                float roundDot = smoothstep(0.25, 0.0, length(frac(bigPosition) - 0.5));
                color += bigStar * roundDot * 3;

                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
