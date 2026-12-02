Shader "And1/NightSkybox"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.106, 0.122, 0.231, 1)
        _MiddleColor ("Middle Color", Color) = (0.357, 0.227, 0.42, 1)
        _HorizonColor ("Horizon Color", Color) = (0.878, 0.478, 0.31, 1)
        _StarDensity ("Star Density", Float) = 300
        _StarAmount ("Star Amount", Range(0, 0.05)) = 0.006
        _MoonDirection ("Moon Direction", Vector) = (-0.5, 0.45, 0.6, 0)
        _MoonSize ("Moon Size", Range(0, 0.01)) = 0.0015
        [HDR] _MoonColor ("Moon Color", Color) = (2, 1.9, 1.6, 1)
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

            float4 _TopColor;
            float4 _MiddleColor;
            float4 _HorizonColor;
            float _StarDensity;
            float _StarAmount;
            float4 _MoonDirection;
            float _MoonSize;
            float4 _MoonColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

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
                float height = saturate(dir.y);

                // gradient: orange at the horizon -> purple -> dark blue at the top
                float3 color = lerp(_HorizonColor.rgb, _MiddleColor.rgb, smoothstep(0, 0.08, height));
                color = lerp(color, _TopColor.rgb, smoothstep(0.08, 0.35, height));

                // stars: split the sky into tiny cells and give each cell a random number,
                // only a few cells get a star, and none close to the horizon
                float3 cell = floor(dir * _StarDensity);
                float random = frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                float star = step(1 - _StarAmount, random) * smoothstep(0.2, 0.5, height);
                color += star;

                // moon: a circle around the moon direction
                float moon = step(1 - _MoonSize, dot(dir, normalize(_MoonDirection.xyz)));
                color = lerp(color, _MoonColor.rgb, moon);

                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
