// The glowing skin inside a rift gate: two layers of fleshy webbing sliding toward a dark, deep centre.
// UV: x is the angle round the gate (0..1), y the distance from its centre (0..1). One texture, two taps, no blending.
Shader "VecnaCurse/Rift Membrane"
{
    Properties
    {
        [MainTexture] _BaseMap ("Web (R), Cloud (G)", 2D) = "gray" {}
        [MainColor] _BaseColor ("Glow", Color) = (1, 0.42, 0.26, 1)
        _DeepColor ("Deep", Color) = (0.1, 0.004, 0.012, 1)
        _Speed ("Speed", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Unlit"
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _DeepColor;
                float _Speed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 webs : TEXCOORD0;
                float2 radiusFog : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float breathe = sin(_Time.y * 1.3 + v.uv.y * 4.0) * 0.02 * (1.0 - v.uv.y);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz * (1.0 + breathe * 0.15));
                float t = frac(_Time.y * 0.01) * 100.0 * _Speed;
                // Whole turns in the angle keep the pattern seamless.
                o.webs.xy = float2(v.uv.x * 2.0 + v.uv.y * 0.5 + t * 0.01, v.uv.y * 0.7 + t * 0.05);
                o.webs.zw = float2(v.uv.x * 3.0 - v.uv.y * 0.8 - t * 0.02, v.uv.y * 1.1 + t * 0.09);
                o.radiusFog = float2(v.uv.y, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.webs.xy).rgb;
                half3 b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.webs.zw).rgb;
                half r = i.radiusFog.x;
                half web = saturate(a.r * 0.9 + b.r * 0.6);
                half heat = web * (0.35 + r * 0.9) + a.g * b.g * 0.55 * r + r * r * r * 0.35;
                half3 colour = lerp(_DeepColor.rgb, _BaseColor.rgb, saturate(heat));
                colour += half3(0.35, 0.22, 0.1) * saturate(heat - 0.75) * 2.0;
                return half4(MixFog(colour, i.radiusFog.y), 1);
            }
            ENDHLSL
        }
    }
}
