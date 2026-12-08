Shader "Fetih/WavingBanner"
{
    Properties
    {
        _BaseMap ("Banner Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _WindSpeed ("Wind Speed", Float) = 4.2
        _WindAmp ("Wave Amplitude", Float) = 0.22
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _WindSpeed;
                float _WindAmp;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float fogCoord : TEXCOORD2; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz;
                float pin = saturate(IN.uv.x);
                float wave = sin(IN.uv.x * 7.5 - _Time.y * _WindSpeed + unity_ObjectToWorld._m03 * 0.4) * _WindAmp * pin;
                posOS.z += wave;
                posOS.y += cos(IN.uv.x * 5.0 - _Time.y * _WindSpeed * 0.8) * _WindAmp * 0.18 * pin;
                VertexPositionInputs pos = GetVertexPositionInputs(posOS);
                OUT.positionHCS = pos.positionCS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                Light mainLight = GetMainLight();
                float ndl = abs(dot(normalize(IN.normalWS), normalize(mainLight.direction))) * 0.45 + 0.55;
                half3 col = tex.rgb * ndl;
                col = MixFog(col, IN.fogCoord);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _BaseMap; fixed4 _BaseColor; float _WindSpeed, _WindAmp;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) {
                v2f o;
                float3 p = v.vertex.xyz;
                p.z += sin(v.uv.x * 7.5 - _Time.y * _WindSpeed) * _WindAmp * saturate(v.uv.x);
                o.pos = UnityObjectToClipPos(float4(p, 1)); o.uv = v.uv; return o;
            }
            fixed4 frag(v2f i) : SV_Target { return tex2D(_BaseMap, i.uv) * _BaseColor; }
            ENDCG
        }
    }
}
