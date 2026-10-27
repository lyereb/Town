Shader "Universal Render Pipeline/2D/SeaWave"
{
    Properties
    {
        _MainTex("Diffuse", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}

        _Speed("Speed", Float) = 0.85
        _Frequency("Frequency", Float) = 8
        _Height("Height", Float) = 0.55
        _Distort("Distort", Range(0, 0.08)) = 0.02
        _Highlight("Highlight", Range(0, 0.5)) = 0.1
        _HighlightColor("Highlight Color", Color) = (0.85, 0.97, 1, 1)

        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip("Flip", Vector) = (1,1,1,1)
        [HideInInspector] _AlphaTex("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex CombinedShapeLightVertex
            #pragma fragment CombinedShapeLightFragment

            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_0 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_1 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_2 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_3 __
            #pragma multi_compile _ DEBUG_DISPLAY

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half2 lightingUV : TEXCOORD1;
                #if defined(DEBUG_DISPLAY)
                float3 positionWS : TEXCOORD2;
                #endif
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);
            float4 _Color;
            half4 _RendererColor;
            float _Speed;
            float _Frequency;
            float _Height;
            float _Distort;
            float _Highlight;
            half4 _HighlightColor;

            #if USE_SHAPE_LIGHT_TYPE_0
            SHAPE_LIGHT(0)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_1
            SHAPE_LIGHT(1)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_2
            SHAPE_LIGHT(2)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_3
            SHAPE_LIGHT(3)
            #endif

            float SeaTime()
            {
                return _Time.y * _Speed;
            }

            float SeaHeight(float2 uv)
            {
                float t = SeaTime();
                float w1 = sin(uv.x * _Frequency + t);
                float w2 = sin(uv.y * _Frequency * 0.65 + uv.x * 2.1 - t * 0.85);
                float w3 = sin((uv.x * 0.6 + uv.y) * _Frequency * 0.45 + t * 1.25);
                return (w1 * 0.5 + w2 * 0.35 + w3 * 0.15) * _Height;
            }

            float3 ApplySeaWave(float3 positionOS, float2 uv)
            {
                float t = SeaTime();
                positionOS.y += SeaHeight(uv);
                positionOS.x += cos(uv.y * _Frequency * 0.65 + t * 0.85) * _Height * 0.22;
                return positionOS;
            }

            float2 SeaWaveUV(float2 uv)
            {
                float t = SeaTime();
                float2 offset;
                offset.x = sin(uv.y * _Frequency + t) * _Distort;
                offset.y = cos(uv.x * _Frequency * 1.15 - t * 0.9) * _Distort;
                return uv + offset;
            }

            float SeaCrest(float2 uv)
            {
                float t = SeaTime();
                float wave = sin(uv.x * _Frequency + uv.y * _Frequency * 0.35 + t);
                return pow(saturate(wave), 6);
            }

            Varyings CombinedShapeLightVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                v.positionOS = ApplySeaWave(v.positionOS, v.uv);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                #if defined(DEBUG_DISPLAY)
                o.positionWS = TransformObjectToWorld(v.positionOS);
                #endif
                o.uv = v.uv;
                o.lightingUV = half2(ComputeScreenPos(o.positionCS / o.positionCS.w).xy);
                o.color = v.color * _Color * _RendererColor;
                return o;
            }

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            half4 CombinedShapeLightFragment(Varyings i) : SV_Target
            {
                float2 uv = SeaWaveUV(i.uv);
                half4 main = i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                main.rgb += SeaCrest(i.uv) * _HighlightColor.rgb * _Highlight;

                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv);
                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, main.a, mask, surfaceData);
                InitializeInputData(i.uv, i.lightingUV, inputData);
                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "NormalsRendering" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex NormalsRenderingVertex
            #pragma fragment NormalsRenderingFragment

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half3 tangentWS : TEXCOORD2;
                half3 bitangentWS : TEXCOORD3;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            float _Speed;
            float _Frequency;
            float _Height;
            float _Distort;

            float SeaTime()
            {
                return _Time.y * _Speed;
            }

            float SeaHeight(float2 uv)
            {
                float t = SeaTime();
                float w1 = sin(uv.x * _Frequency + t);
                float w2 = sin(uv.y * _Frequency * 0.65 + uv.x * 2.1 - t * 0.85);
                float w3 = sin((uv.x * 0.6 + uv.y) * _Frequency * 0.45 + t * 1.25);
                return (w1 * 0.5 + w2 * 0.35 + w3 * 0.15) * _Height;
            }

            float3 ApplySeaWave(float3 positionOS, float2 uv)
            {
                float t = SeaTime();
                positionOS.y += SeaHeight(uv);
                positionOS.x += cos(uv.y * _Frequency * 0.65 + t * 0.85) * _Height * 0.22;
                return positionOS;
            }

            float2 SeaWaveUV(float2 uv)
            {
                float t = SeaTime();
                float2 offset;
                offset.x = sin(uv.y * _Frequency + t) * _Distort;
                offset.y = cos(uv.x * _Frequency * 1.15 - t * 0.9) * _Distort;
                return uv + offset;
            }

            Varyings NormalsRenderingVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                v.positionOS = ApplySeaWave(v.positionOS, v.uv);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = SeaWaveUV(v.uv);
                o.color = v.color;
                o.normalWS = -GetViewForwardDir();
                o.tangentWS = half3(1, 0, 0);
                o.bitangentWS = half3(0, 1, 0);
                return o;
            }

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/NormalsRenderingShared.hlsl"

            half4 NormalsRenderingFragment(Varyings i) : SV_Target
            {
                const half4 mainTex = i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv));
                return NormalsRenderingShared(mainTex, normalTS, i.tangentWS.xyz, i.bitangentWS.xyz, i.normalWS.xyz);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
