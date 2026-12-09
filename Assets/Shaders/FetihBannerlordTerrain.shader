Shader "Fetih/BannerlordTerrain"
{
    Properties
    {
        _MacroAlbedo ("4K Real-Earth Macro Albedo", 2D) = "white" {}
        _MacroNormal ("4K Real-Earth DEM Normal", 2D) = "bump" {}
        _DetailSplat ("Detail Splat (R=Grass G=Rock B=Earth A=Road)", 2D) = "red" {}
        _DetailGrass ("2K CC0 Grass Albedo", 2D) = "gray" {}
        _DetailGrassN ("2K CC0 Grass Normal", 2D) = "bump" {}
        _DetailRock ("2K CC0 Cliff Rock Albedo", 2D) = "gray" {}
        _DetailRockN ("2K CC0 Cliff Rock Normal", 2D) = "bump" {}
        _DetailEarth ("2K CC0 Dry Earth Albedo", 2D) = "gray" {}
        _DetailEarthN ("2K CC0 Dry Earth Normal", 2D) = "bump" {}
        _DetailRoad ("2K CC0 Cobblestone Road Albedo", 2D) = "gray" {}
        _DetailRoadN ("2K CC0 Cobblestone Road Normal", 2D) = "bump" {}
        _DetailForest ("2K CC0 Forest Floor Albedo", 2D) = "gray" {}
        _DetailForestN ("2K CC0 Forest Floor Normal", 2D) = "bump" {}
        _TerrainSize ("Terrain Size (W, H, L, 0)", Vector) = (2600, 40, 1340, 0)
        _MacroNormalStr ("Macro DEM Relief Normal Strength", Range(0.2, 2.5)) = 0.72
        _DetailScale ("Near 2K Detail World Scale", Float) = 0.068
        _DetailAlbedoStr ("2K Full-Color PBR Blend Strength", Range(0.0, 1.0)) = 0.68
        _DetailNormalStr ("2K Micro Normal Strength", Range(0.0, 2.0)) = 1.05
        _HazeColor ("Aerial Perspective Sky Haze", Color) = (0.64, 0.76, 0.87, 1.0)
        _HazeStart ("Aerial Haze Start Distance", Float) = 420.0
        _HazeEnd ("Aerial Haze Max Distance", Float) = 2500.0
        _HazeMax ("Aerial Haze Max Opacity", Range(0.0, 0.75)) = 0.28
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MacroAlbedo);   SAMPLER(sampler_MacroAlbedo);
            TEXTURE2D(_MacroNormal);   SAMPLER(sampler_MacroNormal);
            TEXTURE2D(_DetailSplat);   SAMPLER(sampler_DetailSplat);
            TEXTURE2D(_DetailGrass);   SAMPLER(sampler_DetailGrass);
            TEXTURE2D(_DetailGrassN);  SAMPLER(sampler_DetailGrassN);
            TEXTURE2D(_DetailRock);    SAMPLER(sampler_DetailRock);
            TEXTURE2D(_DetailRockN);   SAMPLER(sampler_DetailRockN);
            TEXTURE2D(_DetailEarth);   SAMPLER(sampler_DetailEarth);
            TEXTURE2D(_DetailEarthN);  SAMPLER(sampler_DetailEarthN);
            TEXTURE2D(_DetailRoad);    SAMPLER(sampler_DetailRoad);
            TEXTURE2D(_DetailRoadN);   SAMPLER(sampler_DetailRoadN);
            TEXTURE2D(_DetailForest);  SAMPLER(sampler_DetailForest);
            TEXTURE2D(_DetailForestN); SAMPLER(sampler_DetailForestN);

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
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float  fogCoord    : TEXCOORD2;
            };

            // Dual-scale anti-tiling sampler (blends crisp near 2K detail with 37°-rotated mid-scale to eliminate grid tiling!)
            half3 SampleDualColor(TEXTURE2D_PARAM(tex, samp), float2 wp, float nearSc, float midSc, float nearW)
            {
                float2 uv1 = wp * nearSc;
                // 37-degree rotation matrix for mid-distance octave
                float2 rotWp = float2(wp.x * 0.7986 - wp.y * 0.6018, wp.x * 0.6018 + wp.y * 0.7986);
                float2 uv2 = rotWp * midSc;
                half3 cNear = SAMPLE_TEXTURE2D(tex, samp, uv1).rgb;
                half3 cMid  = SAMPLE_TEXTURE2D(tex, samp, uv2).rgb;
                return lerp(cMid, cNear, nearW);
            }

            half3 SampleDualNormal(TEXTURE2D_PARAM(tex, samp), float2 wp, float nearSc, float midSc, float nearW)
            {
                float2 uv1 = wp * nearSc;
                float2 rotWp = float2(wp.x * 0.7986 - wp.y * 0.6018, wp.x * 0.6018 + wp.y * 0.7986);
                float2 uv2 = rotWp * midSc;
                half3 nNear = UnpackNormal(SAMPLE_TEXTURE2D(tex, samp, uv1));
                half3 nMid  = UnpackNormal(SAMPLE_TEXTURE2D(tex, samp, uv2));
                return normalize(lerp(nMid, nNear, nearW));
            }

            // True Triplanar sampler for steep mountain rock cliffs (ZERO texture stretching on vertical slopes!)
            half3 SampleTriplanarColor(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 nWS, float sc)
            {
                float3 w = pow(abs(nWS), 4.0);
                w /= (w.x + w.y + w.z + 1e-4);
                half3 cx = SAMPLE_TEXTURE2D(tex, samp, posWS.zy * sc).rgb;
                half3 cy = SAMPLE_TEXTURE2D(tex, samp, posWS.xz * sc).rgb;
                half3 cz = SAMPLE_TEXTURE2D(tex, samp, posWS.xy * sc).rgb;
                return cx * w.x + cy * w.y + cz * w.z;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 mapUV = saturate(IN.positionWS.xz / _TerrainSize.xz);

                // 1) 4K Real-Earth Macro Albedo & High-Res Geological Normal
                half3 macroCol = SAMPLE_TEXTURE2D(_MacroAlbedo, sampler_MacroAlbedo, mapUV).rgb;
                half3 mNormTS  = UnpackNormal(SAMPLE_TEXTURE2D(_MacroNormal, sampler_MacroNormal, mapUV));
                float3 macroN  = normalize(float3(mNormTS.x * _MacroNormalStr, 1.0, mNormTS.y * _MacroNormalStr));
                float3 geomN   = normalize(IN.normalWS);
                float3 baseN   = normalize(lerp(geomN, macroN, 0.68));

                float camDist = length(_WorldSpaceCameraPos - IN.positionWS);
                float detailFade = 1.0 - smoothstep(260.0, 920.0, camDist);
                float nearWeight = 1.0 - smoothstep(45.0, 220.0, camDist);

                half3 albedo = macroCol;
                float3 finalN = baseN;

                if (detailFade > 0.01)
                {
                    half4 splat = SAMPLE_TEXTURE2D(_DetailSplat, sampler_DetailSplat, mapUV);
                    // Automatically inject triplanar cliff rock on genuinely steep mountain faces!
                    float slopeRock = smoothstep(0.24, 0.56, 1.0 - baseN.y);
                    float wRock  = saturate(max(splat.g, slopeRock * 0.92));
                    float wRoad  = splat.a * (1.0 - slopeRock * 0.85);
                    float wEarth = splat.b * (1.0 - wRock * 0.7);
                    // Distinguish lush dark forest floor vs sunlit grass meadow from macro green darkness
                    float darkGreen = smoothstep(0.32, 0.20, macroCol.r) * smoothstep(0.24, 0.34, macroCol.g);
                    float wForest = splat.r * darkGreen * 0.65;
                    float wGrass  = max(0.05, splat.r * (1.0 - darkGreen * 0.55));
                    float wSum = wGrass + wForest + wRock + wEarth + wRoad + 1e-4;
                    wGrass /= wSum; wForest /= wSum; wRock /= wSum; wEarth /= wSum; wRoad /= wSum;

                    float2 wp = IN.positionWS.xz;
                    float nearSc  = _DetailScale;
                    float midSc   = _DetailScale * 0.31;
                    float ultraSc = _DetailScale * 2.55;
                    float ultraW  = 1.0 - smoothstep(18.0, 95.0, camDist);

                    // Sample ALL 5 real 2K CC0 photographed PBR textures (full color + 2K normal maps!)
                    half3 cGrass  = SampleDualColor(TEXTURE2D_ARGS(_DetailGrass,  sampler_DetailGrass),  wp, nearSc, midSc, nearWeight);
                    half3 cForest = SampleDualColor(TEXTURE2D_ARGS(_DetailForest, sampler_DetailForest), wp, nearSc * 1.05, midSc, nearWeight);
                    half3 cEarth  = SampleDualColor(TEXTURE2D_ARGS(_DetailEarth,  sampler_DetailEarth),  wp, nearSc * 0.92, midSc, nearWeight);
                    half3 cRoad   = SampleDualColor(TEXTURE2D_ARGS(_DetailRoad,   sampler_DetailRoad),   wp, nearSc * 1.65, midSc * 1.4, nearWeight);
                    half3 cRock   = SampleTriplanarColor(TEXTURE2D_ARGS(_DetailRock, sampler_DetailRock), IN.positionWS, baseN, nearSc * 0.85);

                    // Inject razor-sharp close-up micro-grain when camera zooms low to ground!
                    if (ultraW > 0.02)
                    {
                        half3 uG = SAMPLE_TEXTURE2D(_DetailGrass, sampler_DetailGrass, wp * ultraSc).rgb;
                        half3 uR = SAMPLE_TEXTURE2D(_DetailRock,  sampler_DetailRock,  wp * ultraSc * 0.9).rgb;
                        half3 uE = SAMPLE_TEXTURE2D(_DetailEarth, sampler_DetailEarth, wp * ultraSc).rgb;
                        cGrass = lerp(cGrass, cGrass * (uG * 1.65 + 0.25), ultraW * 0.42);
                        cRock  = lerp(cRock,  cRock  * (uR * 1.65 + 0.25), ultraW * 0.45);
                        cEarth = lerp(cEarth, cEarth * (uE * 1.65 + 0.25), ultraW * 0.40);
                    }

                    half3 microCol = cGrass * wGrass + cForest * wForest + cRock * wRock + cEarth * wEarth + cRoad * wRoad;

                    // Preserve alpine snowcaps cleanly so rocky cliffs don't overwrite high mountain snow
                    float snowKeep = smoothstep(0.70, 0.86, min(macroCol.r, min(macroCol.g, macroCol.b)));

                    // Color-preserving Soft-Light / PBR Albedo blend: keeps 4K regional climate accuracy while injecting razor-sharp 2K photographed detail!
                    half3 tintMacro = macroCol / max(half3(0.18, 0.18, 0.18), half3(0.45, 0.45, 0.45));
                    half3 colorHarmonized = lerp(microCol, microCol * clamp(macroCol * 2.25, 0.45, 1.55), 0.58);
                    float blendStr = _DetailAlbedoStr * detailFade * (1.0 - snowKeep * 0.72);
                    albedo = lerp(macroCol, colorHarmonized, blendStr);

                    // High-definition 2K tangent-space micro normals
                    half3 nGrass  = SampleDualNormal(TEXTURE2D_ARGS(_DetailGrassN,  sampler_DetailGrassN),  wp, nearSc, midSc, nearWeight);
                    half3 nForest = SampleDualNormal(TEXTURE2D_ARGS(_DetailForestN, sampler_DetailForestN), wp, nearSc * 1.05, midSc, nearWeight);
                    half3 nRock   = SampleDualNormal(TEXTURE2D_ARGS(_DetailRockN,   sampler_DetailRockN),   wp, nearSc * 0.82, midSc, nearWeight);
                    half3 nEarth  = SampleDualNormal(TEXTURE2D_ARGS(_DetailEarthN,  sampler_DetailEarthN),  wp, nearSc * 0.92, midSc, nearWeight);
                    half3 nRoad   = SampleDualNormal(TEXTURE2D_ARGS(_DetailRoadN,   sampler_DetailRoadN),   wp, nearSc * 1.55, midSc * 1.4, nearWeight);

                    half3 dNorm = nGrass * wGrass + nForest * wForest + nRock * wRock * 1.45 + nEarth * wEarth + nRoad * wRoad * 1.25;
                    float dStr = _DetailNormalStr * detailFade * (0.45 + 0.55 * nearWeight);
                    finalN = normalize(baseN + float3(dNorm.x * dStr, 0.0, dNorm.y * dStr));
                }

                // 3) Filmic Matte Bannerlord Lighting + Real URP 4-Cascade Soft Shadows (ZERO plastic sheen!)
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float wrappedNdl = saturate((dot(finalN, L) + 0.10) / 1.10);
                float shadow = lerp(0.30, 1.0, mainLight.shadowAttenuation);

                float upT = saturate(finalN.y * 0.5 + 0.5);
                half3 ambient = SampleSH(finalN) * 0.82;
                float ssao = 1.0;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                    ssao = SampleAmbientOcclusion(screenUV);
                #endif
                half3 lit = albedo * (ambient * lerp(0.32, 1.0, ssao) + mainLight.color * wrappedNdl * shadow * lerp(0.55, 1.0, ssao) * 0.98);

                // Subtle alpine snow crystal glint ONLY on high snow peaks
                float snowMask = smoothstep(0.74, 0.88, min(macroCol.r, min(macroCol.g, macroCol.b)));
                if (snowMask > 0.01)
                {
                    float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                    float nh = saturate(dot(finalN, normalize(L + V)));
                    lit += mainLight.color * pow(nh, 32.0) * 0.14 * snowMask * shadow;
                }

                // 4) Natural Mediterranean Aerial Perspective & Fog
                float hazeT = smoothstep(_HazeStart, _HazeEnd, camDist) * _HazeMax;
                float elevFade = 1.0 - smoothstep(10.0, 38.0, IN.positionWS.y) * 0.30;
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return OUT;
            }
            half4 ShadowPassFragment(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert(Attributes IN) { Varyings OUT; OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz); return OUT; }
            half frag(Varyings IN) : SV_Target { return IN.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(IN.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
