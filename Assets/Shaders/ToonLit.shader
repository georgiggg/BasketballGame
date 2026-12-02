Shader "And1/ToonLit"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Texture", 2D) = "white" {}
        _Cutoff ("See-through Cutoff", Range(0, 1)) = 0
        _ShadowColor ("Shadow Color", Color) = (0.25, 0.3, 0.5, 1)
        _ShadowSoftness ("Shadow Edge Softness", Range(0.001, 0.5)) = 0.05
        _RimColor ("Rim Color (black = off)", Color) = (0, 0, 0, 1)
        _RimSize ("Rim Size", Range(0, 1)) = 0.7
        [HDR] _EmissionColor ("Glow Color", Color) = (0, 0, 0, 1)
        _EmissionMap ("Glow Map", 2D) = "white" {}
        _OutlineColor ("Outline Color", Color) = (0.05, 0.05, 0.1, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.1)) = 0.02
        _Fade ("Fade", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _BaseMap_ST;
            float _Cutoff;
            float4 _ShadowColor;
            float _ShadowSoftness;
            float4 _RimColor;
            float _RimSize;
            float4 _EmissionColor;
            float4 _OutlineColor;
            float _OutlineWidth;
            float _Fade;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_EmissionMap);

        // fade without transparency: skip some pixels in a 2x2 pattern,
        // the lower _Fade is, the more pixels get skipped
        void FadeClip(float4 positionCS)
        {
            float2 pixel = floor(fmod(positionCS.xy, 2));
            float pattern = fmod(pixel.x * 2 + pixel.y * 3, 4) / 4;
            clip(_Fade - pattern - 0.01);
        }
        ENDHLSL

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile _ _LIGHT_COOKIES

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                FadeClip(input.positionCS);
                float4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(texColor.a - _Cutoff);
                float3 baseColor = texColor.rgb * _BaseColor.rgb;

                // main light: instead of a smooth gradient, N dot L is turned into
                // just two tones (lit or shadow) with a small soft edge between them
                // passing the position lets the light use a cookie texture (underwater caustics)
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS), input.positionWS, half4(1, 1, 1, 1));
                float NdotL = dot(normal, mainLight.direction);
                float lit = smoothstep(0, _ShadowSoftness, NdotL) * mainLight.shadowAttenuation;
                float3 color = lerp(baseColor * _ShadowColor.rgb, baseColor * mainLight.color, lit);

                // streetlights: same idea, and the brightness is cut into steps
                // so the light pools on the ground have hard cartoon rings
                int lightCount = GetAdditionalLightsCount();
                for (int i = 0; i < lightCount; i++)
                {
                    Light light = GetAdditionalLight(i, input.positionWS, half4(1, 1, 1, 1));
                    float lightNdotL = smoothstep(0, _ShadowSoftness, dot(normal, light.direction));

                    // light.color is hue * intensity, so split it into brightness and hue
                    float brightness = max(light.color.r, max(light.color.g, light.color.b));
                    float3 hue = light.color / brightness;

                    float amount = brightness * light.distanceAttenuation * light.shadowAttenuation * lightNdotL;
                    amount = floor(saturate(amount) * 3) / 3;
                    color += baseColor * hue * amount;
                }

                // rim light: a bright edge where the surface turns away from the camera
                float rim = 1 - saturate(dot(viewDir, normal));
                rim = step(_RimSize, rim) * lit;
                color += _RimColor.rgb * rim * 0.5;

                color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv).rgb * _EmissionColor.rgb;
                color = MixFog(color, input.fogFactor);
                return float4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 vert(Attributes input) : SV_POSITION
            {
                // push every vertex out along its normal and only draw the back faces,
                // so a slightly bigger dark copy shows around the edges of the model
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                positionWS += normalWS * _OutlineWidth;
                return TransformWorldToHClip(positionWS);
            }

            float4 frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                FadeClip(positionCS);
                return _OutlineColor;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
