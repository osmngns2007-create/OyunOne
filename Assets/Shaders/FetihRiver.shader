Shader "Fetih/RiverWater"
{
    Properties
    {
        _WaveNormal ("Flow Normal Map", 2D) = "bump" {}
        _RiverColor ("River Water Color", Color) = (0.07, 0.27, 0.35, 0.86)
        _SkyColor ("Sky Reflection", Color) = (0.58, 0.72, 0.82, 1.0)
        _FlowSpeed ("Flow Speed", Float) = 0.22
        _IsLake ("Is Lake (0=River, 1=Lake)", Float) = 0.0
        _IsSalt ("Is Salt Lake (0=Fresh, 1=Tuz Golu)", Float) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Offset -2, -2

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_WaveNormal); SAMPLER(sampler_WaveNormal);
            CBUFFER_START(UnityPerMaterial)
                half4 _RiverColor;
                half4 _SkyColor;
                float _FlowSpeed;
                float _IsLake;
                float _IsSalt;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float fogCoord : TEXCOORD2; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.uv = IN.uv;
                OUT.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _FlowSpeed;
                float2 uv1 = IN.positionWS.xz * 0.045 + float2(0.0, -t);
                float2 uv2 = IN.positionWS.xz * 0.095 + float2(t * 0.25, -t * 1.4);
                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal, uv1));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal, uv2));
                half3 nt = normalize(n1 + n2 * 0.6);
                float3 N = normalize(float3(nt.x * 0.35, 1.0, nt.y * 0.35));

                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 R = reflect(-V, N);
                half3 envRefl = GlossyEnvironmentReflection(R, 0.12, 1.0);
                half3 skyRefl = lerp(_SkyColor.rgb, envRefl, 0.58);

                float rad = length(IN.uv * 2.0 - 1.0);
                float shoreNoise = (nt.x + nt.y) * 0.08;
                float fres = 0.06 + 0.94 * pow(1.0 - saturate(dot(N, V)), 4.0);

                half3 col;
                float alpha;
                if (_IsSalt > 0.5)
                {
                    // Gerçek Tuz Gölü: kristalize beyaz tuz kabuğu adacıkları + sığ mineral pembe-turkuaz kanallar + güneş pırıltısı!
                    float2 sp1 = IN.positionWS.xz * 0.022;
                    float2 sp2 = IN.positionWS.xz * 0.068;
                    float m1 = sin(sp1.x * 2.3 + cos(sp1.y * 1.9)) * 0.5 + 0.5;
                    float m2 = sin(sp2.x * 3.1 - sin(sp2.y * 2.7) + nt.x * 2.5) * 0.5 + 0.5;
                    float saltPattern = saturate(m1 * 0.58 + m2 * 0.42);
                    float saltCrust = smoothstep(0.28, 0.88, rad + shoreNoise * 1.8 + (saltPattern - 0.5) * 0.45);
                    float dryShoal  = smoothstep(0.56, 0.84, saltPattern + rad * 0.35);

                    half3 shallowBrine = lerp(half3(0.46, 0.66, 0.68), half3(0.76, 0.67, 0.66), m2 * 0.38);
                    half3 saltWhite    = half3(0.92, 0.91, 0.87);
                    half3 baseCol = lerp(shallowBrine, saltWhite, saturate(saltCrust * 0.78 + dryShoal * 0.55));
                    float ndl = saturate(dot(N, L)) * 0.28 + 0.76;
                    col = lerp(baseCol * ndl, skyRefl, fres * (0.46 - saltCrust * 0.30));
                    float nh = saturate(dot(N, normalize(L + V)));
                    float sparkle = pow(saturate(m2 * (0.65 + nt.y * 0.5)), 6.0) * 0.22;
                    col += mainLight.color * (pow(nh, 160.0) * 0.75 + pow(nh, 22.0) * (0.14 + sparkle) * saltCrust);
                    float edge = 1.0 - smoothstep(0.74, 1.0, rad + shoreNoise * 1.3);
                    alpha = saturate(edge * 0.94);
                }
                else
                {
                    // Gerçek doğal akarsu & göl: neon mavi değil, derin doğal nehir yeşili-laciverti + kıyı yatağına yumuşak geçiş!
                    float shallow = _IsLake > 0.5
                        ? smoothstep(0.55, 0.92, rad + shoreNoise)
                        : (1.0 - smoothstep(0.0, 0.42, IN.uv.x) * smoothstep(1.0, 0.58, IN.uv.x));
                    half3 deepCol = _IsLake > 0.5 ? _RiverColor.rgb : half3(0.055, 0.185, 0.215);
                    half3 bankCol = _IsLake > 0.5 ? half3(0.14, 0.38, 0.40) : half3(0.14, 0.24, 0.21);
                    half3 baseCol = lerp(deepCol, bankCol, shallow * 0.52);
                    col = lerp(baseCol, skyRefl, fres * (_IsLake > 0.5 ? 0.56 : 0.48));
                    float nh = saturate(dot(N, normalize(L + V)));
                    col += mainLight.color * pow(nh, 180.0) * (_IsLake > 0.5 ? 0.95 : 0.65);

                    float edge = _IsLake > 0.5
                        ? 1.0 - smoothstep(0.76, 1.0, rad + shoreNoise)
                        : smoothstep(0.02, 0.38, IN.uv.x) * smoothstep(0.98, 0.62, IN.uv.x);
                    alpha = _RiverColor.a * edge;
                }

                col = MixFog(col, IN.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
