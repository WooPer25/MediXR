Shader "AjnaMed/XRGlitchTransition"
{
    Properties
    {
        _Progress ("Transition Progress", Range(0, 1)) = 0
        _OriginUV ("Origin UV", Vector) = (0.5, 0.5, 0, 0)
        _GlitchColorA ("Glitch Color A", Color) = (0.15, 0.85, 0.95, 1)
        _GlitchColorB ("Glitch Color B", Color) = (0.95, 0.25, 0.55, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Overlay+100"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float _Progress;
                float4 _OriginUV;
                half4 _GlitchColorA;
                half4 _GlitchColorB;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                if (_Progress <= 0.001)
                    return half4(0, 0, 0, 0);

                float2 uv = IN.uv;
                float2 origin = _OriginUV.xy;
                float dist = distance(uv, origin);

                // Phase 0..0.55: expand radially from SELECT button; 0.55..1.0: dissolve out
                float expandT = saturate(_Progress / 0.52);
                float dissolveT = saturate((_Progress - 0.55) / 0.45);

                float maxDist = 1.45;
                float waveRadius = expandT * maxDist;

                // Horizontal digital scan block jitter
                float row = floor(uv.y * 42.0);
                float col = floor(uv.x * 24.0);
                float timeStep = floor(_Time.y * 28.0);
                float rowNoise = Hash21(float2(row, timeStep));
                float blockNoise = Hash21(float2(col + row * 13.0, timeStep));

                float jitter = (rowNoise - 0.5) * 0.14 * (1.0 - dissolveT);
                float edgeDist = dist + jitter;

                // Shockwave ring & covered area
                float insideWave = step(edgeDist, waveRadius);
                float ringBand = smoothstep(waveRadius - 0.14, waveRadius, edgeDist) * insideWave;

                // Dissolve mask in second half
                float dissolveMask = step(dissolveT, blockNoise * 0.85 + 0.15 * (1.0 - dist / maxDist));
                float coverage = (_Progress < 0.55) ? insideWave : dissolveMask;

                if (coverage <= 0.001)
                    return half4(0, 0, 0, 0);

                // Scanlines + RGB glitch bars
                float scanline = 0.78 + 0.22 * sin(uv.y * 260.0 + _Time.y * 24.0);
                float glitchBar = step(0.78, rowNoise) * step(0.45, blockNoise);
                float colorSwitch = step(0.5, Hash21(float2(row * 3.1, timeStep + 7.0)));

                half3 barCol = lerp(_GlitchColorA.rgb, _GlitchColorB.rgb, colorSwitch);
                half3 baseDark = half3(0.02, 0.04, 0.07) * scanline;

                half3 finalCol = lerp(baseDark, barCol, saturate(ringBand * 0.9 + glitchBar * 0.65));
                half finalAlpha = saturate(coverage * (0.94 + ringBand * 0.06));

                return half4(finalCol, finalAlpha);
            }
            ENDHLSL
        }
    }
}
