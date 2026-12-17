Shader "MezhduParami/PixelMap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Map", 2D) = "white" {}
        _Detail ("Edge contrast", Range(0, 1)) = 0.52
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
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _Detail;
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

            half4 Frag(Interpolators i) : SV_Target
            {
                // Preserve fine colour gradients. Blend only across one screen pixel at
                // source texel boundaries instead of blurring the whole enlarged image.
                float2 texel = _MainTex_TexelSize.xy;
                float2 p = i.uv * _MainTex_TexelSize.zw;
                float2 footprint = clamp(fwidth(p), 0.001, 1.0);
                float2 q = floor(p) + 0.5 + clamp((frac(p) - 0.5) / footprint, -0.5, 0.5);
                float2 uv = q * texel;
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half3 n = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0,texel.y)).rgb;
                half3 s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0,texel.y)).rgb;
                half3 e = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(texel.x,0)).rgb;
                half3 w = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(texel.x,0)).rgb;
                half3 high = c.rgb - (n+s+e+w) * 0.25;
                c.rgb = saturate(c.rgb + clamp(high * _Detail, -0.035, 0.035));
                return c * i.color;
            }
            ENDHLSL
        }
    }
}
