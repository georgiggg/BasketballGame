Shader "And1/LightShaft"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.4, 0.9, 0.9, 1)
        _FlickerSpeed ("Flicker Speed", Float) = 0.7
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        // additive: the shaft only adds light, so it never darkens what is behind it
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Color;
            float _FlickerSpeed;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                // brightest in the middle and at the top, fading out at the edges and the bottom
                float sides = sin(input.uv.x * PI);
                float fade = sides * sides * input.uv.y;
                float flicker = 0.75 + 0.25 * sin(_Time.y * _FlickerSpeed + input.positionWS.x);
                return float4(_Color.rgb * fade * flicker, 1);
            }
            ENDHLSL
        }
    }
}
