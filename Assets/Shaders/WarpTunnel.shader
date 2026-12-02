Shader "And1/WarpTunnel"
{
    Properties
    {
        [HideInInspector] _MainTex ("Texture", 2D) = "white" {}
        _Amount ("Amount", Range(0, 1)) = 0
        _ColorA ("Streak Color A", Color) = (0.3, 0.9, 1, 1)
        _ColorB ("Streak Color B", Color) = (1, 0.35, 0.9, 1)
        _DarkColor ("Background", Color) = (0.04, 0.02, 0.12, 1)
        _StreakCount ("Streak Count", Float) = 140
        _Speed ("Speed", Float) = 1.6
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Amount;
            float4 _ColorA;
            float4 _ColorB;
            float4 _DarkColor;
            float _StreakCount;
            float _Speed;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float Random(float n)
            {
                return frac(sin(n * 12.9898) * 43758.5453);
            }

            half4 frag(Varyings input) : SV_Target
            {
                // position from the screen center, corrected so circles stay round
                float2 p = input.uv - 0.5;
                p.x *= _ScreenParams.x / _ScreenParams.y;
                float radius = length(p);
                float angle = atan2(p.y, p.x) / (2.0 * PI) + 0.5;

                // split the screen into thin slices around the center, each slice gets its own random streak
                float slice = floor(angle * _StreakCount);
                float seed = Random(slice);

                // 1 / radius acts like depth, so streaks rush outwards like flying through a tunnel
                float depth = 0.25 / (radius + 0.02) + _Time.y * _Speed * (1.0 + seed * 2.0) + seed * 10.0;
                float streak = smoothstep(0.75, 1.0, frac(depth)) * step(0.35, Random(slice + 7.0));
                float3 streakColor = lerp(_ColorA.rgb, _ColorB.rgb, Random(slice + 3.0)) * 2.0;

                // dark tint first, then streaks, then a bright flash right at the scene change
                float3 color = _DarkColor.rgb;
                float alpha = _Amount * 0.85;
                color = lerp(color, streakColor, streak * _Amount);
                alpha = max(alpha, streak * _Amount);

                float flash = smoothstep(0.8, 1.0, _Amount);
                float3 flashColor = lerp(float3(1, 1, 1), _ColorB.rgb, saturate(radius * 1.5));
                color = lerp(color, flashColor, flash);
                alpha = lerp(alpha, 1.0, flash);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
