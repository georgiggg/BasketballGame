Shader "And1/AuroraSkybox"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.02, 0.03, 0.09, 1)
        _HorizonColor ("Horizon Color", Color) = (0.1, 0.14, 0.26, 1)
        [HDR] _AuroraColor1 ("Aurora Color (bottom)", Color) = (0.2, 1.6, 0.8, 1)
        [HDR] _AuroraColor2 ("Aurora Color (top)", Color) = (0.7, 0.3, 1.4, 1)
        _AuroraSpeed ("Aurora Speed", Float) = 0.15
        _StarDensity ("Star Density", Float) = 350
        _StarAmount ("Star Amount", Range(0, 0.05)) = 0.008
        _MoonDirection ("Moon Direction", Vector) = (0.4, 0.35, -0.8, 0)
        _MoonSize ("Moon Size", Range(0, 0.01)) = 0.0012
        [HDR] _MoonColor ("Moon Color", Color) = (2, 2, 2.2, 1)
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
            float4 _HorizonColor;
            float4 _AuroraColor1;
            float4 _AuroraColor2;
            float _AuroraSpeed;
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
                float3 color = lerp(_HorizonColor.rgb, _TopColor.rgb, smoothstep(0, 0.4, height));

                // aurora: wavy curtains around the sky.
                // angle = where we look around the horizon, the curtain wiggles with sin waves that move over time
                float angle = atan2(dir.z, dir.x);
                float time = _Time.y * _AuroraSpeed;
                float wave = sin(angle * 5 + sin(angle * 3 + time * 2) * 1.5 + time);
                float curtain = smoothstep(-0.3, 1, wave);
                // thin vertical streaks inside the curtain
                float streaks = 0.6 + 0.4 * sin(angle * 90 + time * 4);
                // only from the horizon up to about halfway up the sky
                float band = smoothstep(0.0, 0.06, height) * smoothstep(0.5, 0.15, height);
                float3 auroraColor = lerp(_AuroraColor1.rgb, _AuroraColor2.rgb, smoothstep(0.06, 0.35, height));
                color += auroraColor * curtain * streaks * band * 0.9;

                // stars, like the night sky
                float3 cell = floor(dir * _StarDensity);
                float random = frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                color += step(1 - _StarAmount, random) * smoothstep(0.1, 0.4, height);

                // moon
                float moon = step(1 - _MoonSize, dot(dir, normalize(_MoonDirection.xyz)));
                color = lerp(color, _MoonColor.rgb, moon);

                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
