Shader "Fetih/RealisticWater"
{
    Properties
    {
        _DepthTex ("Water Depth Map (R=Depth)", 2D) = "white" {}
        _ShallowColor ("Shallow Turquoise", Color) = (0.14, 0.62, 0.59, 0.90)
        _DeepColor ("Deep Mediterranean", Color) = (0.04, 0.21, 0.34, 0.98)
        _BlackSeaColor ("Deep Black Sea", Color) = (0.03, 0.13, 0.22, 0.99)
        _FoamColor ("Shoreline Foam", Color) = (0.93, 0.96, 0.95, 1.0)
        _SkyHorizon ("Sky Horizon Reflection", Color) = (0.82, 0.88, 0.90, 1.0)
        _SkyTop ("Sky Zenith Reflection", Color) = (0.26, 0.50, 0.76, 1.0)
        _WaveScale ("Wave Scale", Float) = 0.065
        _WaveSpeed ("Wave Speed", Float) = 0.45
        _FoamWidth ("Shore Foam Width", Range(0.01, 0.35)) = 0.13
        _SpecPower ("Sun Specular Power", Float) = 240.0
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

            TEXTURE2D(_DepthTex);
            SAMPLER(sampler_DepthTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _DepthTex_ST;
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _BlackSeaColor;
                half4 _FoamColor;
                half4 _SkyHorizon;
                half4 _SkyTop;
                float _WaveScale;
                float _WaveSpeed;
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

            // Fast smooth procedural wave height (zero extra texture required)
            float waveHash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }
            float waveNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = waveHash(i);
                float b = waveHash(i + float2(1.0, 0.0));
                float c = waveHash(i + float2(0.0, 1.0));
                float d = waveHash(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }
            float waveHeight(float2 p, float t)
            {
                float w1 = waveNoise(p * 1.0 + float2(t * 0.42, t * 0.25));
                float w2 = waveNoise(p * 2.3 + float2(-t * 0.55, t * 0.38)) * 0.55;
                float w3 = waveNoise(p * 5.2 + float2(t * 0.85, -t * 0.62)) * 0.25;
                return w1 + w2 + w3;
            }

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
                // Depth map R: 0 on land, 0..1 in sea
                half4 depthSample = SAMPLE_TEXTURE2D(_DepthTex, sampler_DepthTex, saturate(IN.uv));
                float depth = depthSample.r;
                if (depthSample.b > 0.85 && depth < 0.005) discard;

                float t = _Time.y * _WaveSpeed;
                float2 wp = IN.positionWS.xz * _WaveScale;

                // Analytical-style finite-difference wave normal
                float e = 0.08;
                float hC = waveHeight(wp, t);
                float hX = waveHeight(wp + float2(e, 0.0), t);
                float hZ = waveHeight(wp + float2(0.0, e), t);
                float3 N = normalize(float3((hC - hX) * 1.65, 1.0, (hC - hZ) * 1.65));

                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);

                // Regional color: Black Sea (NE corner: u > 0.72, v > 0.75) darker indigo
                float blackSea = smoothstep(0.68, 0.88, IN.uv.x) * smoothstep(0.72, 0.90, IN.uv.y);
                half3 deepCol = lerp(_DeepColor.rgb, _BlackSeaColor.rgb, blackSea);
                half3 waterCol = lerp(_ShallowColor.rgb, deepCol, smoothstep(0.02, 0.68, depth));

                // Subtle shallow caustics
                float caustic = pow(saturate(hC * 0.58), 3.0) * (1.0 - smoothstep(0.02, 0.35, depth));
                waterCol += half3(0.10, 0.22, 0.20) * caustic;

                // Fresnel sky reflection
                float fresnel = 0.04 + 0.96 * pow(1.0 - saturate(dot(N, V)), 4.5);
                float3 R = reflect(-V, N);
                half3 skyRefl = lerp(_SkyHorizon.rgb, _SkyTop.rgb, saturate(R.y * 1.4));

                float ndl = saturate(dot(N, L)) * 0.30 + 0.70;
                half3 col = lerp(waterCol * ndl, skyRefl, fresnel * 0.72);

                // Sun glitter
                float3 H = normalize(L + V);
                float nh = saturate(dot(N, H));
                col += mainLight.color * (pow(nh, _SpecPower) * 2.8 + pow(nh, 42.0) * 0.14);

                // Animated shoreline surf foam
                float surfWave = sin(depth * 55.0 - _Time.y * 2.1 + hC * 4.0) * 0.5 + 0.5;
                float shoreMask = 1.0 - smoothstep(0.0, _FoamWidth, depth);
                float foam = shoreMask * smoothstep(0.55, 0.92, surfWave * 0.72 + hC * 0.25);
                foam += (1.0 - smoothstep(0.0, 0.025, depth)) * 0.75;
                foam = saturate(foam);
                col = lerp(col, _FoamColor.rgb, foam * 0.75);

                half alpha = lerp(0.45, 0.97, smoothstep(0.0, 0.32, depth));
                alpha = max(alpha, max(fresnel * 0.85, foam * 0.9));

                col = MixFog(col, IN.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }

    // ---- SubShader 2: Built-in Render Pipeline Fallback (never pink!) ----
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

            sampler2D _DepthTex;
            float4 _DepthTex_ST;
            fixed4 _ShallowColor, _DeepColor, _BlackSeaColor, _FoamColor, _SkyHorizon, _SkyTop;
            float _WaveScale, _WaveSpeed, _FoamWidth, _SpecPower;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wpos : TEXCOORD1; UNITY_FOG_COORDS(2) };

            float whash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float wnoise(float2 p) {
                float2 i = floor(p), f = frac(p), u = f*f*(3.0-2.0*f);
                return lerp(lerp(whash(i), whash(i+float2(1,0)), u.x), lerp(whash(i+float2(0,1)), whash(i+float2(1,1)), u.x), u.y);
            }
            float wheight(float2 p, float t) {
                return wnoise(p + float2(t*0.42, t*0.25)) + wnoise(p*2.3 + float2(-t*0.55, t*0.38))*0.55;
            }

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
                if (ds.b > 0.85 && depth < 0.005) discard;
                float t = _Time.y * _WaveSpeed;
                float2 wp = i.wpos.xz * _WaveScale;
                float hC = wheight(wp, t);
                float3 N = normalize(float3((hC - wheight(wp + float2(0.08,0), t))*1.6, 1.0, (hC - wheight(wp + float2(0,0.08), t))*1.6));
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float bs = smoothstep(0.68, 0.88, i.uv.x) * smoothstep(0.72, 0.90, i.uv.y);
                fixed3 deepCol = lerp(_DeepColor.rgb, _BlackSeaColor.rgb, bs);
                fixed3 col = lerp(_ShallowColor.rgb, deepCol, smoothstep(0.02, 0.68, depth));
                float fres = 0.04 + 0.96 * pow(1.0 - saturate(dot(N, V)), 4.5);
                col = lerp(col, lerp(_SkyHorizon.rgb, _SkyTop.rgb, saturate(reflect(-V, N).y)), fres * 0.7);
                float nh = saturate(dot(N, normalize(L + V)));
                col += fixed3(1.0, 0.93, 0.80) * pow(nh, _SpecPower) * 2.2;
                float foam = saturate((1.0 - smoothstep(0.0, _FoamWidth, depth)) * (sin(depth*55.0 - _Time.y*2.1 + hC*4.0)*0.5+0.5) + (1.0 - smoothstep(0.0, 0.025, depth))*0.75);
                col = lerp(col, _FoamColor.rgb, foam * 0.75);
                fixed alpha = max(lerp(0.45, 0.97, smoothstep(0.0, 0.32, depth)), max(fres*0.85, foam*0.9));
                UNITY_APPLY_FOG(i.fogCoord, col);
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}
