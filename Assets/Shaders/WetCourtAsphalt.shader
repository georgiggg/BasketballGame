Shader "And1/Wet Court Asphalt"
{
    Properties
    {
        _BaseColor ("Court Color", Color) = (0.239, 0.431, 0.549, 1)
        _ShadowColor ("Shadow Color", Color) = (0.25, 0.3, 0.5, 1)
        _ShadowSoftness ("Shadow Edge Softness", Range(0.001, 0.5)) = 0.05
        _Wetness ("Wetness", Range(0, 1)) = 0
        _DrySmoothness ("Dry Asphalt Smoothness", Range(0, 1)) = 0.15
        _PuddleSmoothness ("Water Smoothness", Range(0, 1)) = 0.94
        _ReflectionStrength ("Puddle Reflection Strength", Range(0, 2)) = 1.15
        [HideInInspector] _CourtReflection ("Court Reflection Probe", Cube) = "" {}
        [HideInInspector] _CourtReflectionDecode ("Reflection Probe HDR Decode", Vector) = (1, 1, 0, 0)
        [HideInInspector] _CourtProbePosition ("Reflection Probe Position", Vector) = (0, 0, 0, 0)
        [HideInInspector] _CourtProbeMin ("Reflection Probe Bounds Min", Vector) = (0, 0, 0, 0)
        [HideInInspector] _CourtProbeMax ("Reflection Probe Bounds Max", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Court Asphalt"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half _ShadowSoftness;
                half _Wetness;
                half _DrySmoothness;
                half _PuddleSmoothness;
                half _ReflectionStrength;
                float4 _CourtReflectionDecode;
                float4 _CourtProbePosition;
                float4 _CourtProbeMin;
                float4 _CourtProbeMax;
            CBUFFER_END
            TEXTURECUBE(_CourtReflection);
            SAMPLER(sampler_CourtReflection);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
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

            float Hash(float2 coordinate)
            {
                float3 seed = frac(float3(coordinate.xyx) * 0.1031);
                seed += dot(seed, seed.yzx + 33.33);
                return frac((seed.x + seed.y) * seed.z);
            }

            float Noise(float2 coordinate)
            {
                float2 cell = floor(coordinate);
                float2 offset = frac(coordinate);
                offset = offset * offset * (3.0 - 2.0 * offset);
                float a = lerp(Hash(cell), Hash(cell + float2(1, 0)), offset.x);
                float b = lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), offset.x);
                return lerp(a, b, offset.y);
            }

            half Puddles(float2 floorPosition)
            {
                float broad = Noise(floorPosition * 0.47 + float2(7.0, 3.0));
                float boundary = Noise(floorPosition * 1.45 - float2(2.0, 7.0));
                // A shallow low spot near center court joins a few of the smaller rain pools.
                float depression = 1.0 - saturate(length((floorPosition - float2(-2.1, 6.7)) * float2(0.42, 0.31)));
                float waterLevel = broad * 0.64 + boundary * 0.22;
                float lowSpot = smoothstep(0.28, 0.72, depression + (boundary - 0.5) * 0.44);
                return max(smoothstep(0.5, 0.67, waterLevel), lowSpot);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half lit = smoothstep(0, _ShadowSoftness, dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 asphalt = lerp(_BaseColor.rgb * _ShadowColor.rgb, _BaseColor.rgb * sun.color, lit);

                int lightCount = GetAdditionalLightsCount();
                for (int i = 0; i < lightCount; i++)
                {
                    Light lamp = GetAdditionalLight(i, input.positionWS, half4(1, 1, 1, 1));
                    half diffuse = smoothstep(0, _ShadowSoftness, dot(normal, lamp.direction));
                    half brightness = max(lamp.color.r, max(lamp.color.g, lamp.color.b));
                    half falloff = lamp.distanceAttenuation * lamp.shadowAttenuation;
                    half level = floor(saturate(brightness * falloff * diffuse) * 3.0) / 3.0;
                    asphalt += _BaseColor.rgb * lamp.color * (level / max(brightness, 0.0001));
                }

                if (_Wetness > 0.0 && normal.y > 0.5)
                {
                    float2 floorPosition = input.positionWS.xz;
                    half puddle = Puddles(floorPosition);
                    half damp = _Wetness * (0.25 + 0.75 * puddle);
                    half smoothness = lerp(_DrySmoothness, _PuddleSmoothness, saturate(damp * 1.08));
                    half grain = Noise(floorPosition * 32.0);
                    asphalt *= (1.0 - damp * 0.38) * lerp(1.0 + (grain - 0.5) * 0.1, 1.0, puddle);

                    half rippleX = sin(input.positionWS.x * 5.2 + input.positionWS.z * 1.3 + _Time.y * 0.8);
                    half rippleZ = cos(input.positionWS.z * 7.1 - input.positionWS.x * 1.8 + _Time.y);
                    half3 waterNormal = normalize(normal + half3(rippleX, 0.0, rippleZ) * (0.012 * puddle));
                    half3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                    half3 reflection = reflect(-view, waterNormal);
                    half fresnel = Pow4(1.0 - saturate(dot(view, waterNormal)));
                    half3 projected = BoxProjectedCubemapDirection(reflection, input.positionWS,
                        _CourtProbePosition, _CourtProbeMin, _CourtProbeMax);
                    half mip = PerceptualRoughnessToMipmapLevel(1.0 - smoothness);
                    half4 encoded = SAMPLE_TEXTURECUBE_LOD(_CourtReflection, sampler_CourtReflection, projected, mip);
                    half3 reflectedLight = DecodeHDREnvironment(encoded, _CourtReflectionDecode);
                    half reflectionWeight = _ReflectionStrength * damp * (0.42 + 0.55 * fresnel);
                    asphalt = lerp(asphalt, reflectedLight, saturate(reflectionWeight));
                }

                return half4(MixFog(asphalt, input.fog), 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
