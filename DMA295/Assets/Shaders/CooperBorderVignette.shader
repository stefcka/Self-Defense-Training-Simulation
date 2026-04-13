Shader "StandGuard/CooperBorderVignette"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BorderColor ("Border Color", Color) = (1, 0.9, 0.2, 0.3)
        _BorderWidth ("Border Width", Range(0, 0.5)) = 0.15
        _BorderSoftness ("Border Softness", Range(0.01, 0.5)) = 0.1
        _Intensity ("Intensity", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        LOD 100

        Pass
        {
            Name "CooperBorderVignette"

            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ STEREO_INSTANCING_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BorderColor;
                float _BorderWidth;
                float _BorderSoftness;
                float _Intensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Sample the source texture
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

                // Calculate vignette effect using elliptical distance from center
                float2 uv = input.uv;
                float2 center = float2(0.5, 0.5);
                float2 dist = abs(uv - center) * 2.0; // Distance from center (0-1 range)

                // Calculate elliptical vignette (oval shape matches screen aspect better)
                float vignette = length(dist);

                // Calculate the inner and outer edges
                float innerEdge = 1.0 - _BorderWidth - _BorderSoftness;
                float outerEdge = 1.0 - _BorderWidth;

                // Smooth falloff from inner to outer edge
                float vignetteStrength = smoothstep(innerEdge, outerEdge, vignette);

                // Apply additional softness at the very edges
                vignetteStrength = pow(vignetteStrength, 1.0 - _BorderSoftness * 0.5);

                // Apply intensity
                vignetteStrength *= _Intensity;

                // Blend border color with scene
                half4 borderColor = _BorderColor;
                borderColor.a *= vignetteStrength;

                // Alpha blend the border over the scene
                col.rgb = lerp(col.rgb, borderColor.rgb, borderColor.a);

                return col;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
