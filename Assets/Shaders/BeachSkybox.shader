Shader "And1/BeachSkybox"
{
    Properties
    {
        _TopColor ("Upper sky", Color) = (0.16, 0.23, 0.42, 1)
        _MiddleColor ("Sunset band", Color) = (0.69, 0.36, 0.50, 1)
        _HorizonColor ("Open horizon", Color) = (0.83, 0.53, 0.54, 1)
        _WarmHorizon ("Sunward horizon", Color) = (1.00, 0.73, 0.48, 1)
        _SunDirection ("Sun direction", Vector) = (-0.95, 0.06, 0.30, 0)
        [HDR] _SunColor ("Sun color", Color) = (2.45, 1.64, 0.96, 1)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _MiddleColor;
                float4 _HorizonColor;
                float4 _WarmHorizon;
                float4 _SunDirection;
                float4 _SunColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float3 sun = normalize(_SunDirection.xyz);
                float sunAzimuth = saturate(dot(normalize(ray.xz + 0.000001), normalize(sun.xz)));
                float3 horizon = lerp(_HorizonColor.rgb, _WarmHorizon.rgb, pow(sunAzimuth, 12.0));
                float height = max(ray.y, 0.0);
                float3 sky = lerp(horizon, _MiddleColor.rgb, smoothstep(0.005, 0.22, height));
                sky = lerp(sky, _TopColor.rgb, smoothstep(0.16, 0.71, height));

                // Long, broken cloud wisps follow the horizon and leave the sun readable.
                float bearing = atan2(ray.z, -ray.x);
                float cloudTrail = sin(bearing * 10.0 + 1.9) * 0.012 + sin(bearing * 31.0) * 0.005;
                float lower = 1.0 - smoothstep(0.005, 0.015, abs(height - 0.143 - cloudTrail));
                float upper = 1.0 - smoothstep(0.006, 0.019, abs(height - 0.217 + cloudTrail * 0.7));
                float breaks = smoothstep(-0.25, 0.65, sin(bearing * 19.0) + sin(bearing * 37.0 + 1.5) * 0.37);
                float clouds = (lower * 0.52 + upper * 0.24) * breaks * smoothstep(0.06, 0.09, height);
                sky = lerp(sky, lerp(_MiddleColor.rgb, horizon, 0.44), clouds);

                float angle = 1.0 - saturate(dot(ray, sun));
                float glow = exp(-angle * 74.0) * smoothstep(-0.01, 0.035, ray.y);
                float disk = 1.0 - smoothstep(0.00045, 0.00057, angle);
                sky += _SunColor.rgb * glow * 0.14;
                sky = lerp(sky, _SunColor.rgb, disk);
                return float4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
