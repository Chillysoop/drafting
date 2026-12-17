// Step 45: the race art. Texture x vertex colour x _Tint, lit by one sun and a flat ambient that RaceView sets as globals
// (_GFSunDir points toward the sun, _GFSunCol is its colour times intensity, _GFAmbient the ambient). The lighting is the
// same sum the harness's preview renderer uses (ambient + sun * max(0, n.l)), so the approval shots match the game.
// _Unlit = 1 skips the sun (lights, the broadcast bug). _Cutoff > 0 cuts out texels below it (the catch fence).
// Double-sided: a back face turns its normal round so both sides light the same way.
Shader "GreenFlag/Art"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Unlit ("Unlit", Float) = 0
        _Cutoff ("Alpha cutoff", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Art"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _Tint;
            half _Unlit;
            half _Cutoff;
            CBUFFER_END
            float4 _GFSunDir;
            half4 _GFSunCol;
            half4 _GFAmbient;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 posWS : TEXCOORD2; half4 color : COLOR; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                o.color = v.color * _Tint;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (_Cutoff > 0 && t.a < _Cutoff) discard;
                half3 albedo = t.rgb * i.color.rgb;
                if (_Unlit > 0.5) return half4(albedo, 1);
                float3 n = normalize(i.normalWS);
                float3 toEye = _WorldSpaceCameraPos - i.posWS;
                if (dot(n, toEye) < 0) n = -n;
                half k = max(0, dot(n, normalize(_GFSunDir.xyz)));
                return half4(albedo * (_GFAmbient.rgb + _GFSunCol.rgb * k), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
