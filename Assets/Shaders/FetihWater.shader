Shader "Fetih/RealisticWater"
{
    Properties
    {
        _DepthTex ("Water Depth Map (R=Depth, B=Land)", 2D) = "white" {}
        _WaveNormal ("Wave Normal Map", 2D) = "bump" {}
        _FoamTex ("Lacy Sea Foam Texture", 2D) = "white" {}
        _ShallowColor ("Shallow Turquoise", Color) = (0.11, 0.55, 0.54, 0.92)
        _MidColor ("Aegean Sapphire", Color) = (0.05, 0.28, 0.44, 0.96)
        _DeepColor ("Deep Mediterranean", Color) = (0.03, 0.16, 0.29, 0.99)
        _BlackSeaColor ("Deep Black Sea", Color) = (0.02, 0.10, 0.19, 0.99)
        _FoamColor ("Shoreline Foam", Color) = (0.94, 0.97, 0.97, 1.0)
        _SkyHorizon ("Sky Horizon Reflection", Color) = (0.80, 0.87, 0.91, 1.0)
        _SkyTop ("Sky Zenith Reflection", Color) = (0.22, 0.46, 0.72, 1.0)
        _WaveScale ("Wave Tiling", Float) = 0.018
        _WaveSpeed ("Wave Speed", Float) = 0.035
        _NormalStrength ("Wave Normal Strength", Range(0.05, 1.5)) = 0.42
        _FoamWidth ("Shore Foam Width", Range(0.01, 0.25)) = 0.11
        _SpecPower ("Sun Specular Power", Float) = 360.0
    }

    // ---- SubShader 1: Universal Render Pipeline (URP) ----
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "FetihWaterURP"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_DepthTex);    SAMPLER(sampler_DepthTex);
            TEXTURE2D(_WaveNormal);  SAMPLER(sampler_WaveNormal);
            TEXTURE2D(_FoamTex);     SAMPLER(sampler_FoamTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _DepthTex_ST;
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _BlackSeaColor;
                half4 _FoamColor;
                half4 _SkyHorizon;
                half4 _SkyTop;
                float _WaveScale;
                float _WaveSpeed;
                float _NormalStrength;
                float _FoamWidth;
                float _SpecPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _DepthTex);
                OUT.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 depthSample = SAMPLE_TEXTURE2D(_DepthTex, sampler_DepthTex, saturate(IN.uv));
                float depth = depthSample.r;
                if (depthSample.b > 0.85 && depth < 0.004) discard;

                float t = _Time.y * _WaveSpeed;
                float2 wp = IN.positionWS.xz * _WaveScale;

                // 3-layer tiled ocean wave normals (silky, zero blotches!)
                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal, wp * 1.0 + float2(t * 0.70, t * 0.42)));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal, wp * 2.1 + float2(-t * 0.95, t * 0.65)));
                half3 n3 = UnpackNormal(SAMPLE_TEXTURE2D(_WaveNormal, sampler_WaveNormal, wp * 4.7 + float2(t * 1.35, -t * 1.05)));
                half3 nt = normalize(n1 * 0.55 + n2 * 0.35 + n3 * 0.20);
                float3 N = normalize(float3(nt.x * _NormalStrength, 1.0, nt.y * _NormalStrength));

                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);

                // Regional depth absorption: turquoise cove -> Aegean/Med sapphire -> Deep Black Sea indigo
                float blackSea = smoothstep(0.30, 0.42, IN.uv.x) * (1.0 - smoothstep(0.84, 0.92, IN.uv.x)) * smoothstep(0.64, 0.76, IN.uv.y);
                half3 deepCol = lerp(_DeepColor.rgb, _BlackSeaColor.rgb, blackSea);
                half3 waterCol = lerp(_ShallowColor.rgb, _MidColor.rgb, smoothstep(0.01, 0.28, depth));
                waterCol = lerp(waterCol, deepCol, smoothstep(0.24, 0.78, depth));

                // Subtle shallow sun caustics
                float caustic = pow(saturate(nt.x * nt.y * 2.2 + 0.52), 3.0) * (1.0 - smoothstep(0.02, 0.26, depth));
                waterCol += half3(0.08, 0.20, 0.19) * caustic;

                // Fresnel real HDRI skybox reflection + Mediterranean horizon blend
                float fresnel = 0.04 + 0.96 * pow(1.0 - saturate(dot(N, V)), 4.4);
                float3 R = reflect(-V, N);
                half3 envRefl = GlossyEnvironmentReflection(R, 0.08, 1.0);
                half3 gradRefl = lerp(_SkyHorizon.rgb, _SkyTop.rgb, saturate(R.y * 1.45));
                half3 skyRefl = lerp(gradRefl, envRefl, 0.72);

                float ndl = saturate(dot(N, L)) * 0.25 + 0.75;
                half3 col = lerp(waterCol * ndl, skyRefl, fresnel * 0.68);

                // Crisp Mediterranean sun sparkle
                float3 H = normalize(L + V);
                float nh = saturate(dot(N, H));
                col += mainLight.color * (pow(nh, _SpecPower) * 1.85 + pow(nh, 52.0) * 0.08);

                // Delicate rolling Mediterranean shoreline surf lines (NO blotchy wide dots!)
                half foamTex = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, wp * 8.5 + float2(t * 0.55, -t * 0.35)).r;
                float fineWave = sin(depth * 115.0 - _Time.y * 2.2 + foamTex * 2.4) * 0.5 + 0.5;
                float surfLine = (1.0 - smoothstep(0.0, _FoamWidth * 0.55, depth)) * smoothstep(0.62, 0.94, fineWave * 0.72 + foamTex * 0.36);
                float shoreRim = (1.0 - smoothstep(0.0, 0.018, depth)) * (0.48 + foamTex * 0.42);
                float foam = saturate(surfLine * 0.62 + shoreRim * 0.78);
                col = lerp(col, _FoamColor.rgb, foam * 0.72);

                half alpha = saturate(smoothstep(0.0, 0.032, depth) * 0.72 + smoothstep(0.025, 0.22, depth) * 0.27);
                alpha = max(alpha, max(fresnel * 0.65 * smoothstep(0.0, 0.04, depth), foam * 0.82));

                col = MixFog(col, IN.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }

    // ---- SubShader 2: Built-in Fallback ----
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _DepthTex, _WaveNormal, _FoamTex;
            float4 _DepthTex_ST;
            fixed4 _ShallowColor, _MidColor, _DeepColor, _BlackSeaColor, _FoamColor, _SkyHorizon, _SkyTop;
            float _WaveScale, _WaveSpeed, _NormalStrength, _FoamWidth, _SpecPower;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wpos : TEXCOORD1; UNITY_FOG_COORDS(2) };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = TRANSFORM_TEX(v.uv, _DepthTex);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 ds = tex2D(_DepthTex, saturate(i.uv));
                float depth = ds.r;
                if (ds.b > 0.85 && depth < 0.004) discard;
                float t = _Time.y * _WaveSpeed;
                float2 wp = i.wpos.xz * _WaveScale;
                float3 n1 = UnpackNormal(tex2D(_WaveNormal, wp + float2(t*0.7, t*0.42)));
                float3 n2 = UnpackNormal(tex2D(_WaveNormal, wp*2.1 + float2(-t*0.95, t*0.65)));
                float3 nt = normalize(n1*0.6 + n2*0.4);
                float3 N = normalize(float3(nt.x * _NormalStrength, 1.0, nt.y * _NormalStrength));
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float bs = smoothstep(0.68, 0.88, i.uv.x) * smoothstep(0.72, 0.90, i.uv.y);
                fixed3 deepCol = lerp(_DeepColor.rgb, _BlackSeaColor.rgb, bs);
                fixed3 col = lerp(_ShallowColor.rgb, _MidColor.rgb, smoothstep(0.01, 0.28, depth));
                col = lerp(col, deepCol, smoothstep(0.24, 0.78, depth));
                float fres = 0.03 + 0.97 * pow(1.0 - saturate(dot(N, V)), 4.6);
                col = lerp(col, lerp(_SkyHorizon.rgb, _SkyTop.rgb, saturate(reflect(-V, N).y)), fres * 0.62);
                float nh = saturate(dot(N, normalize(L + V)));
                col += fixed3(1.0, 0.93, 0.82) * pow(nh, _SpecPower) * 1.6;
                fixed ft = tex2D(_FoamTex, wp*4.2 + float2(t*0.4, -t*0.3)).r;
                float foam = saturate((1.0 - smoothstep(0.0, _FoamWidth, depth)) * smoothstep(0.45, 0.88, (sin(depth*70.0 - _Time.y*2.0 + ft*3.5)*0.5+0.5)*0.6 + ft*0.55) + (1.0 - smoothstep(0.0, 0.024, depth))*0.65);
                col = lerp(col, _FoamColor.rgb, foam * 0.76);
                fixed alpha = max(lerp(0.50, 0.98, smoothstep(0.0, 0.24, depth)), max(fres*0.85, foam*0.9));
                UNITY_APPLY_FOG(i.fogCoord, col);
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}
