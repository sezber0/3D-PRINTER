// Köşe renklerini kullanan, mobil için hafif aydınlatma. Işık hesabı prototipteki gibi gamma uzayında yapılır.
Shader "BaskiKralligi/VertexColorLit"
{
    Properties
    {
        _BaseMap ("Doku", 2D) = "white" {}
        _Glow ("Isiktan bagimsiz (1 = kendi rengi)", Range(0, 1)) = 0
        _Sky ("Gok isigi (rgb) ve siddeti (a)", Vector) = (1, 1, 1, 0.7)
        _Ground ("Yer isigi (rgb)", Vector) = (0.788, 0.663, 0.812, 1)
        _Sun ("Gunes (rgb) ve siddeti (a)", Vector) = (1, 0.957, 0.863, 0.42)
        _ClipY ("Kesme yuksekligi", Float) = 1000
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Toggle(_HEIGHT_CLIP)] _HeightClip ("Yukseklikten kes", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _Glow;
            float4 _Sky;
            float4 _Ground;
            float4 _Sun;
            float _ClipY;
            float _Cull;
            float _HeightClip;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        void HeightClip(float y)
        {
            #if defined(_HEIGHT_CLIP)
            clip(_ClipY - y);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ _HEIGHT_CLIP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 col : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; half3 col : COLOR; };

            V vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.ws = TransformObjectToWorld(i.pos.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.col = i.col.rgb;
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                HeightClip(i.ws.y);
                half3 n = normalize(i.n) * (front ? 1 : -1);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws), i.ws, half4(1, 1, 1, 1));
                half3 light = lerp(_Ground.rgb, _Sky.rgb, n.y * 0.5 + 0.5) * _Sky.a
                            + _Sun.rgb * _Sun.a * saturate(dot(n, l.direction)) * l.shadowAttenuation;
                half3 c = i.col * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                c = saturate(c * lerp(light, half3(1, 1, 1), _Glow));
                #ifndef UNITY_COLORSPACE_GAMMA
                c = SRGBToLinear(c);
                #endif
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ _HEIGHT_CLIP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float y : TEXCOORD0; };
            V vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                o.y = ws.y;
                o.cs = TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(i.n), _LightDirection));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.cs.z = max(o.cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target { HeightClip(i.y); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ _HEIGHT_CLIP
            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float y : TEXCOORD0; };
            V vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                o.y = ws.y;
                o.cs = TransformWorldToHClip(ws);
                return o;
            }
            half4 frag(V i) : SV_Target { HeightClip(i.y); return i.cs.z; }
            ENDHLSL
        }
    }
}
