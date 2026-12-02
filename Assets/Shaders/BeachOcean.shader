Shader "And1/BeachOcean"
{
    Properties
    {
        _ShallowColor ("Shallows", Color) = (0.23, 0.59, 0.58, 1)
        _DeepColor ("Open sea", Color) = (0.13, 0.30, 0.47, 1)
        _HorizonColor ("Open horizon", Color) = (0.83, 0.53, 0.54, 1)
        _WarmHorizon ("Sunward horizon", Color) = (1.00, 0.73, 0.48, 1)
        _FoamColor ("Foam", Color) = (0.96, 0.87, 0.74, 1)
        _SunDirection ("Sun direction", Vector) = (-0.95, 0.06, 0.30, 0)
        [HDR] _ReflectionColor ("Reflection", Color) = (1.45, 0.88, 0.49, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "Beach Ocean"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _HorizonColor;
                float4 _WarmHorizon;
                float4 _FoamColor;
                float4 _SunDirection;
                float4 _ReflectionColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float time = _Time.y;
                float shoreline = -26.5 + sin(p.y * 0.14) * 0.74 + sin(p.y * 0.37 + 1.14) * 0.4;
                float surge = sin(time * 0.75 + p.y * 0.17) * 0.31;
                float depth = shoreline - p.x - surge;
                clip(depth + 0.08);

                float3 ray = normalize(input.positionWS - GetCameraPositionWS());
                float sunAzimuth = saturate(dot(normalize(ray.xz), normalize(_SunDirection.xz)));
                float3 haze = lerp(_HorizonColor.rgb, _WarmHorizon.rgb, pow(sunAzimuth, 12.0));
                float distanceToCamera = distance(GetCameraPositionWS().xz, p);
                float nearWater = 1.0 - smoothstep(80.0, 240.0, distanceToCamera);
                float wave = sin(depth * 1.36 + sin(p.y * 0.38 + time * 0.16) * 0.7 + time * 1.22);
                float ripples = sin(p.x * 2.62 + p.y * 0.31 + time * 1.64)
                    * sin(p.y * 1.41 - p.x * 0.42 - time * 0.56);
                float3 water = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(2.0, 42.0, depth));
                water *= 0.93 + wave * 0.07 * nearWater + ripples * 0.045 * nearWater;

                float breakup = smoothstep(-0.6, 0.32, sin(p.y * 0.86 + depth * 0.42)
                    + sin(p.y * 1.89 - time * 0.35) * 0.55);
                float foamRim = 1.0 - smoothstep(0.07, 0.42 + breakup * 0.28, depth);
                float foamBreak = smoothstep(0.78, 0.97, wave) * (1.0 - smoothstep(1.5, 7.0, depth)) * breakup;
                water = lerp(water, _FoamColor.rgb, saturate(foamRim * 0.8 + foamBreak * 0.58));

                float reflectBand = pow(sunAzimuth, lerp(160.0, 420.0, smoothstep(34.0, 160.0, distanceToCamera)));
                float reflectDistance = smoothstep(30.0, 94.0, distanceToCamera) * (1.0 - smoothstep(220.0, 430.0, distanceToCamera));
                float streaks = 0.24 + smoothstep(-0.02, 0.83, wave + ripples * 0.47) * 0.65;
                water += _ReflectionColor.rgb * reflectBand * reflectDistance * streaks * 0.52;

                float horizon = smoothstep(100.0, 390.0, distanceToCamera);
                return float4(lerp(water, haze, horizon), 1.0);
            }
            ENDHLSL
        }
    }
}
