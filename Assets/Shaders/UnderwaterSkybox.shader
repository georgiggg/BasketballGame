Shader "And1/UnderwaterSkybox"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.02, 0.12, 0.2, 1)
        _WaterColor ("Water Color", Color) = (0.05, 0.38, 0.5, 1)
        _SurfaceColor ("Surface Color", Color) = (0.45, 0.85, 0.9, 1)
        [HDR] _SunColor ("Sun Glow Color", Color) = (1.6, 1.9, 1.8, 1)
        _RippleScale ("Ripple Scale", Float) = 9
        _RippleSpeed ("Ripple Speed", Float) = 0.4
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

            float4 _DeepColor;
            float4 _WaterColor;
            float4 _SurfaceColor;
            float4 _SunColor;
            float _RippleScale;
            float _RippleSpeed;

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

                // gradient: dark water below, blue-green in the middle, bright near the surface
                // (at the horizon it is exactly the water color, which is also the fog color)
                float3 color = lerp(_DeepColor.rgb, _WaterColor.rgb, smoothstep(-0.3, 0.0, dir.y));
                color = lerp(color, _SurfaceColor.rgb, smoothstep(0.35, 0.9, dir.y));

                // the water surface seen from below: two sets of moving waves crossing each other
                float2 surface = dir.xz / max(dir.y, 0.05) * _RippleScale;
                float time = _Time.y * _RippleSpeed;
                float waves = sin(surface.x + time * 2) * sin(surface.y * 1.3 - time) + sin(surface.x * 0.7 - surface.y + time * 1.5);
                float ripple = smoothstep(0.9, 1.6, waves) * smoothstep(0.3, 0.8, dir.y);
                color += ripple * _SurfaceColor.rgb * 0.6;

                // glow where the sun shines down through the water
                float sun = pow(saturate(dir.y), 12);
                color += sun * _SunColor.rgb;

                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
