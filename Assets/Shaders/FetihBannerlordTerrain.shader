Shader "Fetih/BannerlordTerrain"
{
    Properties
    {
        _MacroAlbedo ("4K Real-Earth Macro Albedo", 2D) = "white" {}
        _MacroNormal ("4K Real-Earth DEM Normal", 2D) = "bump" {}
        _DetailSplat ("Detail Splat (R=Grass G=Rock B=Earth A=Road)", 2D) = "red" {}
        _DetailGrass ("Detail Grass Albedo", 2D) = "gray" {}
        _DetailGrassN ("Detail Grass Normal", 2D) = "bump" {}
        _DetailRock ("Detail Rock Albedo", 2D) = "gray" {}
        _DetailRockN ("Detail Rock Normal", 2D) = "bump" {}
        _DetailEarth ("Detail Earth Albedo", 2D) = "gray" {}
        _DetailEarthN ("Detail Earth Normal", 2D) = "bump" {}
        _DetailRoad ("Detail Road Albedo", 2D) = "gray" {}
        _DetailRoadN ("Detail Road Normal", 2D) = "bump" {}
        _TerrainSize ("Terrain Size (W, H, L, 0)", Vector) = (2600, 76, 1340, 0)
        _MacroNormalStr ("Macro DEM Relief Normal Strength", Range(0.2, 2.5)) = 1.35
        _DetailScale ("Micro Detail World Scale", Float) = 0.042
        _DetailAlbedoStr ("Micro Detail Albedo Strength", Range(0.0, 1.0)) = 0.42
        _DetailNormalStr ("Micro Detail Normal Strength", Range(0.0, 1.5)) = 0.65
        _HazeColor ("Aerial Perspective Sky Haze", Color) = (0.64, 0.75, 0.84, 1.0)
        _HazeStart ("Aerial Haze Start Distance", Float) = 260.0
        _HazeEnd ("Aerial Haze Max Distance", Float) = 1950.0
        _HazeMax ("Aerial Haze Max Opacity", Range(0.0, 0.85)) = 0.48
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-100" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MacroAlbedo);  SAMPLER(sampler_MacroAlbedo);
            TEXTURE2D(_MacroNormal);  SAMPLER(sampler_MacroNormal);
            TEXTURE2D(_DetailSplat);  SAMPLER(sampler_DetailSplat);
            TEXTURE2D(_DetailGrass);  SAMPLER(sampler_DetailGrass);
            TEXTURE2D(_DetailGrassN); SAMPLER(sampler_DetailGrassN);
            TEXTURE2D(_DetailRock);   SAMPLER(sampler_DetailRock);
            TEXTURE2D(_DetailRockN);  SAMPLER(sampler_DetailRockN);
            TEXTURE2D(_DetailEarth);  SAMPLER(sampler_DetailEarth);
            TEXTURE2D(_DetailEarthN); SAMPLER(sampler_DetailEarthN);
            TEXTURE2D(_DetailRoad);   SAMPLER(sampler_DetailRoad);
            TEXTURE2D(_DetailRoadN);  SAMPLER(sampler_DetailRoadN);

            CBUFFER_START(UnityPerMaterial)
                float4 _TerrainSize;
                float _MacroNormalStr;
                float _DetailScale;
                float _DetailAlbedoStr;
                float _DetailNormalStr;
                half4 _HazeColor;
                float _HazeStart;
                float _HazeEnd;
                float _HazeMax;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float  fogCoord    : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                // World XZ -> [0..1] map UV (U=0 West -> 1 East, V=0 South -> 1 North — matches Unity Texture2D!)
                float2 mapUV = saturate(IN.positionWS.xz / _TerrainSize.xz);

                // 1) 4K Real-Earth Macro Albedo & 4K High-Definition DEM Relief Normal
                half3 macroCol = SAMPLE_TEXTURE2D(_MacroAlbedo, sampler_MacroAlbedo, mapUV).rgb;
                half3 mNormTS  = UnpackNormal(SAMPLE_TEXTURE2D(_MacroNormal, sampler_MacroNormal, mapUV));
                // Convert DEM normal (X=East, Y=North, Z=Up) to World Space normal
                float3 macroN = normalize(float3(mNormTS.x * _MacroNormalStr, 1.0, mNormTS.y * _MacroNormalStr));
                float3 geomN  = normalize(IN.normalWS);
                float3 baseN  = normalize(lerp(geomN, macroN, 0.72));

                // 2) Close-Up Micro-Detail PBR Albedo + Micro Normal (fades out gently at orbital distance to prevent tiling!)
                float camDist = length(_WorldSpaceCameraPos - IN.positionWS);
                float detailFade = 1.0 - smoothstep(140.0, 520.0, camDist);

                half3 albedo = macroCol;
                float3 finalN = baseN;

                if (detailFade > 0.01)
                {
                    half4 splat = SAMPLE_TEXTURE2D(_DetailSplat, sampler_DetailSplat, mapUV);
                    float sSum = splat.r + splat.g + splat.b + splat.a + 1e-4;
                    splat /= sSum;

                    float2 dUV = IN.positionWS.xz * _DetailScale;
                    float2 rUV = IN.positionWS.xz * (_DetailScale * 1.45);

                    half3 dGr = SAMPLE_TEXTURE2D(_DetailGrass, sampler_DetailGrass, dUV).rgb;
                    half3 dRk = SAMPLE_TEXTURE2D(_DetailRock,  sampler_DetailRock,  dUV * 0.85).rgb;
                    half3 dEa = SAMPLE_TEXTURE2D(_DetailEarth, sampler_DetailEarth, dUV * 0.90).rgb;
                    half3 dRd = SAMPLE_TEXTURE2D(_DetailRoad,  sampler_DetailRoad,  rUV).rgb;

                    // Extract high-frequency micro contrast around neutral 1.0 so macro climate color stays 100% authentic!
                    half microLum = dot(dGr, half3(0.3, 0.59, 0.11)) * splat.r
                                  + dot(dRk, half3(0.3, 0.59, 0.11)) * splat.g
                                  + dot(dEa, half3(0.3, 0.59, 0.11)) * splat.b
                                  + dot(dRd, half3(0.3, 0.59, 0.11)) * splat.a;
                    float microFactor = lerp(1.0, clamp(microLum * 2.15, 0.58, 1.42), _DetailAlbedoStr * detailFade);
                    albedo *= microFactor;

                    // Blend micro normal maps into world normal
                    half3 nGr = UnpackNormal(SAMPLE_TEXTURE2D(_DetailGrassN, sampler_DetailGrassN, dUV));
                    half3 nRk = UnpackNormal(SAMPLE_TEXTURE2D(_DetailRockN,  sampler_DetailRockN,  dUV * 0.85));
                    half3 nEa = UnpackNormal(SAMPLE_TEXTURE2D(_DetailEarthN, sampler_DetailEarthN, dUV * 0.90));
                    half3 nRd = UnpackNormal(SAMPLE_TEXTURE2D(_DetailRoadN,  sampler_DetailRoadN,  rUV));
                    half3 dNorm = nGr * splat.r + nRk * splat.g * 1.35 + nEa * splat.b + nRd * splat.a;
                    float dStr = _DetailNormalStr * detailFade;
                    finalN = normalize(baseN + float3(dNorm.x * dStr, 0.0, dNorm.y * dStr));
                }

                // 3) Matte Natural Bannerlord Lighting + Real URP 4-Cascade Soft Shadows (ZERO plastic sheen!)
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float ndl = saturate(dot(finalN, L));
                // Soft velvet earth wrap-diffuse so shadow sides retain rich Mediterranean atmospheric bounce
                float wrappedNdl = saturate((dot(finalN, L) + 0.12) / 1.12);
                float shadow = lerp(0.28, 1.0, mainLight.shadowAttenuation);

                // Hemisphere sky/ground ambient (cool Mediterranean sky in shadows, warm earth bounce underneath)
                float upT = saturate(finalN.y * 0.5 + 0.5);
                half3 ambient = lerp(unity_AmbientGround.rgb * 0.9, unity_AmbientSky.rgb * 1.15, upT);
                half3 lit = albedo * (ambient * 0.72 + mainLight.color * wrappedNdl * shadow * 0.95);

                // Subtle alpine snow crystal glint ONLY on bright high snowcaps (never on grass!)
                float snowMask = smoothstep(0.74, 0.88, min(macroCol.r, min(macroCol.g, macroCol.b)));
                if (snowMask > 0.01)
                {
                    float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                    float nh = saturate(dot(finalN, normalize(L + V)));
                    lit += mainLight.color * pow(nh, 32.0) * 0.14 * snowMask * shadow;
                }

                // 4) Photographic Mediterranean Aerial Perspective (distant mountain ranges turn softly sky-blue!)
                float hazeT = smoothstep(_HazeStart, _HazeEnd, camDist) * _HazeMax;
                float elevFade = 1.0 - smoothstep(14.0, 72.0, IN.positionWS.y) * 0.35;
                lit = lerp(lit, _HazeColor.rgb, hazeT * elevFade);
                lit = MixFog(lit, IN.fogCoord);

                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return OUT;
            }
            half4 ShadowPassFragment(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
