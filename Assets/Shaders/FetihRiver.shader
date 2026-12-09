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
                    // Gerçek Tuz Gölü: ortada sığ turkuaz-gümüş mineral su -> kıyıda parlayan beyaz tuz kabuğu!
                    float saltCrust = smoothstep(0.45, 0.90, rad + shoreNoise * 1.6);
                    half3 shallowBrine = half3(0.44, 0.62, 0.65);
                    half3 saltWhite    = half3(0.88, 0.87, 0.84);
                    half3 baseCol = lerp(shallowBrine, saltWhite, saltCrust);
                    float ndl = saturate(dot(N, L)) * 0.25 + 0.78;
                    col = lerp(baseCol * ndl, skyRefl, fres * (0.48 - saltCrust * 0.32));
                    float nh = saturate(dot(N, normalize(L + V)));
                    col += mainLight.color * (pow(nh, 180.0) * 0.85 + pow(nh, 28.0) * 0.12 * saltCrust);
                    float edge = 1.0 - smoothstep(0.76, 1.0, rad + shoreNoise);
                    alpha = saturate(edge * 0.92);
                }
                else
                {
                    // Gerçek göl / nehir: kıyıya yaklaştıkça sığlaşan turkuaz geçiş + yumuşak kenar!
                    float shallow = _IsLake > 0.5 ? smoothstep(0.55, 0.92, rad + shoreNoise) : 0.0;
                    half3 baseCol = lerp(_RiverColor.rgb, half3(0.14, 0.42, 0.44), shallow * 0.55);
                    col = lerp(baseCol, skyRefl, fres * 0.58);
                    float nh = saturate(dot(N, normalize(L + V)));
                    col += mainLight.color * pow(nh, 220.0) * 1.1;

                    float edge = _IsLake > 0.5
                        ? 1.0 - smoothstep(0.78, 1.0, rad + shoreNoise)
                        : smoothstep(0.0, 0.34, IN.uv.x) * smoothstep(1.0, 0.66, IN.uv.x);
                    alpha = _RiverColor.a * edge;
                }

                col = MixFog(col, IN.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
