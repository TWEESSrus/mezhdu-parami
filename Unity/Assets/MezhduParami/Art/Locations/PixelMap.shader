Shader "MezhduParami/PixelMap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Map", 2D) = "white" {}
        _Detail ("Edge contrast", Range(0, 3)) = 1.55
        _Steps ("Light levels", Range(12, 64)) = 28
        _Tone ("Tone grouping", Range(0, 1)) = 0.75
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _Detail;
                float _Steps;
                float _Tone;
            CBUFFER_END

            struct Vertex
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Interpolators
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Interpolators Vert(Vertex v)
            {
                Interpolators o;
                o.position = TransformObjectToHClip(v.position);
                // Translate the entire illustration by the same fraction of a
                // screen pixel, including any independently drawn shop canopies.
                float2 origin = TransformWorldToHClip(float3(0, 0, 0)).xy * _ScaledScreenParams.xy * 0.5;
                o.position.xy += (round(origin) - origin) * 2.0 / _ScaledScreenParams.xy;
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            // Read the original texels on a fixed world grid. The same source
            // texture can still use regular filtered sampling on the minimap.
            float3 ReadMap(int2 p)
            {
                float3 rgb = LOAD_TEXTURE2D(_MainTex, clamp(p, 0, int2(_MainTex_TexelSize.zw) - 1)).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb = sqrt(max(rgb, 0));
                #endif
                return rgb;
            }

            float Lightness(float3 c) { return dot(c, float3(0.27, 0.62, 0.11)); }

            half4 Frag(Interpolators i) : SV_Target
            {
                int2 p = int2(i.uv * _MainTex_TexelSize.zw);
                float3 c = ReadMap(p);
                float3 n = ReadMap(p + int2(0, 1));
                float3 s = ReadMap(p + int2(0,-1));
                float3 w = ReadMap(p + int2(-1,0));
                float3 e = ReadMap(p + int2( 1,0));
                float3 mean = (n + s + w + e) * 0.25;
                float3 lo = min(min(n, s), min(w, e));
                float3 hi = max(max(n, s), max(w, e));
                float edge = smoothstep(0.035, 0.13, Lightness(hi - lo));

                // Smooth small speckles inside a colour area. Only increase
                // contrast across edges, with a bound to avoid bright halos.
                float3 wide = (ReadMap(p + int2(2, 0)) + ReadMap(p - int2(2, 0)) +
                               ReadMap(p + int2(0, 2)) + ReadMap(p - int2(0, 2))) * 0.25;
                float3 high = c - lerp(mean, wide, 0.42);
                float3 detail = clamp(c + high * _Detail, min(lo, c) - 0.035, max(hi, c) + 0.035);
                c = lerp(lerp(c, mean, 0.6), detail, edge);

                // Group values in perceptual space without rounding the three
                // channels independently, preserving the original hue.
                float luma = Lightness(c);
                c = saturate(c + (round(luma * _Steps) / _Steps - luma) * _Tone);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    c *= c;
                #endif
                return half4(c, 1) * i.color;
            }
            ENDHLSL
        }
    }
}
