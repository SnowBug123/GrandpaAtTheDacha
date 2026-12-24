// Die Muster-Looks des AW-Mannequins: Sunset, Marble, Neon, Galaxy, Hologram
// und Pearl. Die Looks der Frau sind dieselben Muster in anderen Farben (Rose
// Quartz = Marble, Magenta = Neon, Nebula = Galaxy, Aurora = Hologram) - die
// Farben kommen als _AWPatternA..D vom Material.
//
// Nachgebaut aus static/assets/figure-looks.js im Community-Repo (die Buehne
// des Portals). Die GLSL-Schnipsel dort und AWLookPattern hier muessen dasselbe
// rechnen - aendert sich ein Look im Web, geht er hier mit. Die sieben
// einfachen Looks brauchen diesen Shader nicht; sie sind Kopien der Mannequin-
// Materialien (AWMannequinLooks.cs).
//
// Zwei SubShader, EIN Muster:
//   - URP: eigener Forward-Pass, beleuchtet ueber UniversalFragmentPBR wie URP
//     Lit - die Gelenkringe daneben sind URP Lit, beide sollen im selben Licht
//     stehen. Gebaut nur aus oeffentlichen URP-Bausteinen, die es seit URP 12
//     gibt; PackageRequirements laesst ihn in Projekten ohne URP weg, statt
//     Kompilierfehler zu melden.
//   - Built-in: Surface Shader mit Standard-Beleuchtung. noforwardadd, weil
//     der Additiv-Pass mit der Blend-Einstellung des Materials (Hologram)
//     nicht zusammengeht; die Aufhelllichter der Vorschau landen dann in den
//     Spherical Harmonics.
// HDRP bekommt diesen Shader nicht (AWMannequinLooks faellt dort auf die
// Grundfarben zurueck).
//
// Das Muster steckt zweimal in dieser Datei, je Programmblock einmal: HLSLINCLUDE
// erreicht keinen CGPROGRAM-Block, und eine .hlsl daneben reist beim Kopieren
// nicht mit (GetDependencies kennt keine Includes).
//
// Die Ruhelage kommt aus TEXCOORD3, im Raum der Web-Figur: z senkrecht und oben
// NEGATIV, etwa -1..1. Das Mannequin hat keine UVs, und Unity liefert die Ecken
// schon verformt - AWMannequinLooks schreibt sie in eine Kopie der Mesh.

Shader "Hidden/AW/MannequinLook"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5
        _Metallic ("Metallic", Range(0, 1)) = 0
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)

        // Die Farben des Musters je Look - dieselben Zahlen wie in
        // figure-looks.js, gesetzt von AWMannequinLooks (roh, ohne Farbraum).
        [HideInInspector] _AWPatternA ("Pattern A", Vector) = (1, 1, 1, 0)
        [HideInInspector] _AWPatternB ("Pattern B", Vector) = (1, 1, 1, 0)
        [HideInInspector] _AWPatternC ("Pattern C", Vector) = (1, 1, 1, 0)
        [HideInInspector] _AWPatternD ("Pattern D", Vector) = (1, 1, 1, 0)

        // Fuer die aus URP Lit geliehenen Passes (Schatten, Tiefe).
        [HideInInspector] _BaseMap ("Base Map", 2D) = "white" {}
        [HideInInspector] _Cutoff ("Alpha Cutoff", Float) = 0.5

        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  URP
    // ═══════════════════════════════════════════════════════════════════════
    SubShader
    {
        PackageRequirements
        {
            "com.unity.render-pipelines.universal"
        }

        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex AWLookVertex
            #pragma fragment AWLookFragment

            #pragma shader_feature_local_fragment _ AW_LOOK_SUNSET AW_LOOK_MARBLE AW_LOOK_NEON AW_LOOK_GALAXY AW_LOOK_HOLOGRAM AW_LOOK_PEARL

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            // Forward+ heisst seit Unity 6.1 _CLUSTER_LIGHT_LOOP; das alte
            // Keyword meldet dort bei jeder Variante eine Warnung.
            #if UNITY_VERSION >= 600010
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #else
            #pragma multi_compile _ _FORWARD_PLUS
            #endif
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Smoothness;
                half _Metallic;
                half4 _EmissionColor;
                half _Cutoff;
                float4 _AWPatternA;
                float4 _AWPatternB;
                float4 _AWPatternC;
                float4 _AWPatternD;
            CBUFFER_END

            // ── Das Muster (zweite Kopie im Built-in-Block unten) ──────────

            float awHash(float3 p)
            {
                p = frac(p * 0.3183099 + float3(0.1, 0.2, 0.3));
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float awNoise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(awHash(i + float3(0, 0, 0)), awHash(i + float3(1, 0, 0)), f.x),
                                 lerp(awHash(i + float3(0, 1, 0)), awHash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(awHash(i + float3(0, 0, 1)), awHash(i + float3(1, 0, 1)), f.x),
                                 lerp(awHash(i + float3(0, 1, 1)), awHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float awFbm(float3 p)
            {
                float v = 0.0;
                float a = 0.5;
                [unroll]
                for (int i = 0; i < 5; i++)
                {
                    v += a * awNoise(p);
                    p = p * 2.03 + float3(1.7, 9.2, 3.1);
                    a *= 0.5;
                }
                return v;
            }

            // obj: Ruhelage im Raum der Web-Figur. world: Weltlage nach dem
            // Verformen. viewPos: Lage im Kameraraum (Kamera schaut nach -z).
            // rim: 0 frontal, 1 am Rand.
            void AWLookPattern(float3 obj, float3 world, float3 viewPos, float rim, float time,
                inout float3 albedo, inout float3 emission, inout float alpha)
            {
            #if defined(AW_LOOK_SUNSET)
                //  Von den Fuessen zum Kopf: Violett, Rosa, Orange, Gelb.
                float t = saturate(-obj.z * 0.52 + 0.5);
                float3 c = lerp(float3(0.23, 0.03, 0.39), float3(0.86, 0.15, 0.47), smoothstep(0.0, 0.45, t));
                c = lerp(c, float3(0.98, 0.45, 0.09), smoothstep(0.42, 0.8, t));
                c = lerp(c, float3(0.99, 0.88, 0.28), smoothstep(0.78, 1.0, t));
                albedo = pow(c, (float3)2.2);
            #elif defined(AW_LOOK_MARBLE)
                //  Gratrauschen: weiche Adern mit Verlauf statt harter Risse.
                //  A = heller Stein, B = dunkler Stein, C = Adern (Marble, Rose Quartz).
                float3 p = obj * 2.6;
                float ridge = 1.0 - abs(2.0 * awFbm(p + awFbm(p * 0.7) * 1.8) - 1.0);
                float fine = 1.0 - abs(2.0 * awFbm(p * 2.3 + 11.0) - 1.0);
                float v = pow(ridge, 7.0) * 0.75 + pow(fine, 12.0) * 0.35;
                float3 stone = lerp(_AWPatternA.rgb, _AWPatternB.rgb, awFbm(p * 3.0));
                albedo = pow(lerp(stone, _AWPatternC.rgb, saturate(v)), (float3)2.2);
            #elif defined(AW_LOOK_NEON)
                //  Ein Hauch Farbe an den Kanten; A = die Farbe (Neon, Magenta).
                emission += _AWPatternA.rgb * pow(rim, 4.5) * 0.3;
            #elif defined(AW_LOOK_GALAXY)
                //  Nebel und Sterne FEST IM BILD, aus der Blickrichtung. A, B = die zwei
                //  Nebel, C = wo beide sich treffen, D = Kanten (Galaxy, Nebula).
                float3 dir = normalize(viewPos);
                float2 s = dir.xy / max(-dir.z, 0.2);
                float n1 = awFbm(float3(s * 2.6, time * 0.015));
                float n2 = awFbm(float3(s * 5.5 + 7.3, 2.0 - time * 0.01));
                float3 neb = float3(0.004, 0.003, 0.018);
                neb += _AWPatternA.rgb * pow(smoothstep(0.5, 0.82, n1), 1.5);
                neb += _AWPatternB.rgb * pow(smoothstep(0.55, 0.85, n2), 1.5);
                neb += _AWPatternC.rgb * smoothstep(0.62, 0.8, n1) * smoothstep(0.55, 0.8, n2) * 0.7;

                //  Sterne in fester PIXELgroesse. s haengt am Sichtfeld: ein Stern
                //  fester Groesse in s wurde bei engem Sichtfeld und grossem Bild zum
                //  Fleck. fwidth(s) = s je Pixel - VOR der Schleife, deren if ist
                //  ungleichmaessiger Kontrollfluss. Zu dichte Schichten blenden aus,
                //  statt als Rauschen zu flimmern.
                float2 sPx = fwidth(s);
                float pxS = max(max(sPx.x, sPx.y), 1e-6);
                float3 stars = 0;
                [unroll]
                for (int l = 0; l < 3; l++)
                {
                    float scale = l == 0 ? 140.0 : (l == 1 ? 70.0 : 30.0);
                    float2 g = s * scale;
                    float2 cell = floor(g);
                    float h = awHash(float3(cell, l * 13.0));
                    if (h > (l == 0 ? 0.86 : (l == 1 ? 0.93 : 0.975)))
                    {
                        float cellPx = 1.0 / (pxS * scale);
                        float2 c = float2(awHash(float3(cell, 3.0)), awHash(float3(cell, 5.0))) * 0.6 + 0.2;
                        float d = length(frac(g) - c) * cellPx;
                        float r = min(l == 0 ? 0.55 : (l == 1 ? 0.75 : 1.0), cellPx * 0.2);
                        float core = exp(-d * d / (r * r + 0.2));
                        float halo = l == 2 ? 0.22 * exp(-d / (r * 2.5)) : 0.0;
                        float tw = 0.6 + 0.4 * sin(time * (1.5 + h * 3.0) + h * 40.0);
                        float fade = smoothstep(1.5, 4.0, cellPx);
                        float3 tint = lerp(float3(0.78, 0.86, 1.0), float3(1.0, 0.9, 0.8), awHash(float3(cell, 7.0 + l)));
                        stars += tint * (core + halo) * tw * fade * (l == 0 ? 0.9 : (l == 1 ? 1.2 : 1.7));
                    }
                }
                emission += neb + stars + _AWPatternD.rgb * pow(rim, 3.0) * 0.35;
            #elif defined(AW_LOOK_HOLOGRAM)
                //  Durchscheinend, Kanten hell, Linien laufen nach oben. A = Farbe an den
                //  Fuessen, B = am Kopf (Hologram: beide gleich, Aurora: Rosa zu Violett).
                float r = pow(rim, 1.6);
                float scan = 0.72 + 0.28 * step(0.5, frac(world.y * 38.0 - time * 0.6));
                float3 tone = lerp(_AWPatternA.rgb, _AWPatternB.rgb, saturate(-obj.z * 0.5 + 0.5));
                emission += tone * (0.22 + r * 1.1) * scan;
                alpha = 0.34 + r * 0.55;
            #elif defined(AW_LOOK_PEARL)
                //  Perlmutt: A = Grundton, darin weiche Wolken zwischen Rosa und Blau,
                //  zu den Kanten ein Schimmer - nur diese zwei Toene, ein voller
                //  Regenbogen brachte Gruen und Gelb und sah schmutzig aus.
                float n = awFbm(obj * 1.6);
                float3 nacre = lerp(float3(1.0, 0.86, 0.93), float3(0.84, 0.91, 1.0), smoothstep(0.35, 0.65, n));
                albedo = pow(_AWPatternA.rgb * nacre, (float3)2.2);
                float3 irid = lerp(float3(1.0, 0.72, 0.88), float3(0.7, 0.84, 1.0), 0.5 + 0.5 * sin(6.2832 * (rim * 0.9 + n * 0.5)));
                emission += irid * (0.08 + 0.5 * pow(rim, 1.4));
            #endif
            }

            // ── Der Pass ───────────────────────────────────────────────────

            struct AWAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 bindPose : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct AWVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 bindPose : TEXCOORD2;
                half4 fogAndVertexLight : TEXCOORD3;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD4;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            AWVaryings AWLookVertex(AWAttributes input)
            {
                AWVaryings output = (AWVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS);

                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.bindPose = input.bindPose;
                output.fogAndVertexLight = half4(
                    ComputeFogFactor(position.positionCS.z),
                    VertexLighting(position.positionWS, normal.normalWS));
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(position);
            #endif
                return output;
            }

            half4 AWLookFragment(AWVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 normalWS = normalize(input.normalWS);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float rim = 1.0 - saturate(dot(normalWS, viewDirWS));

                float3 albedo = _BaseColor.rgb;
                float3 emission = _EmissionColor.rgb;
                float alpha = 1.0;
                AWLookPattern(input.bindPose, input.positionWS, TransformWorldToView(input.positionWS),
                    rim, _Time.y, albedo, emission, alpha);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = emission;
                surface.occlusion = 1;
                surface.alpha = alpha;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                inputData.shadowCoord = input.shadowCoord;
            #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #endif
                inputData.fogCoord = input.fogAndVertexLight.x;
                inputData.vertexLighting = input.fogAndVertexLight.yzw;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = alpha;
                return color;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  Built-in
    // ═══════════════════════════════════════════════════════════════════════
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]

        CGPROGRAM
        #pragma surface AWLookSurface Standard fullforwardshadows vertex:AWLookVertex keepalpha noforwardadd addshadow
        #pragma target 3.5
        #pragma shader_feature_local _ AW_LOOK_SUNSET AW_LOOK_MARBLE AW_LOOK_NEON AW_LOOK_GALAXY AW_LOOK_HOLOGRAM AW_LOOK_PEARL

        half4 _BaseColor;
        half _Smoothness;
        half _Metallic;
        half4 _EmissionColor;
        float4 _AWPatternA;
        float4 _AWPatternB;
        float4 _AWPatternC;
        float4 _AWPatternD;

        // ── Das Muster (erste Kopie im URP-Block oben) ─────────────────────

        float awHash(float3 p)
        {
            p = frac(p * 0.3183099 + float3(0.1, 0.2, 0.3));
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        float awNoise(float3 x)
        {
            float3 i = floor(x);
            float3 f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(awHash(i + float3(0, 0, 0)), awHash(i + float3(1, 0, 0)), f.x),
                             lerp(awHash(i + float3(0, 1, 0)), awHash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(awHash(i + float3(0, 0, 1)), awHash(i + float3(1, 0, 1)), f.x),
                             lerp(awHash(i + float3(0, 1, 1)), awHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        float awFbm(float3 p)
        {
            float v = 0.0;
            float a = 0.5;
            [unroll]
            for (int i = 0; i < 5; i++)
            {
                v += a * awNoise(p);
                p = p * 2.03 + float3(1.7, 9.2, 3.1);
                a *= 0.5;
            }
            return v;
        }

        void AWLookPattern(float3 obj, float3 world, float3 viewPos, float rim, float time,
            inout float3 albedo, inout float3 emission, inout float alpha)
        {
        #if defined(AW_LOOK_SUNSET)
            //  Von den Fuessen zum Kopf: Violett, Rosa, Orange, Gelb.
            float t = saturate(-obj.z * 0.52 + 0.5);
            float3 c = lerp(float3(0.23, 0.03, 0.39), float3(0.86, 0.15, 0.47), smoothstep(0.0, 0.45, t));
            c = lerp(c, float3(0.98, 0.45, 0.09), smoothstep(0.42, 0.8, t));
            c = lerp(c, float3(0.99, 0.88, 0.28), smoothstep(0.78, 1.0, t));
            albedo = pow(c, (float3)2.2);
        #elif defined(AW_LOOK_MARBLE)
            //  Gratrauschen: weiche Adern mit Verlauf statt harter Risse.
            //  A = heller Stein, B = dunkler Stein, C = Adern (Marble, Rose Quartz).
            float3 p = obj * 2.6;
            float ridge = 1.0 - abs(2.0 * awFbm(p + awFbm(p * 0.7) * 1.8) - 1.0);
            float fine = 1.0 - abs(2.0 * awFbm(p * 2.3 + 11.0) - 1.0);
            float v = pow(ridge, 7.0) * 0.75 + pow(fine, 12.0) * 0.35;
            float3 stone = lerp(_AWPatternA.rgb, _AWPatternB.rgb, awFbm(p * 3.0));
            albedo = pow(lerp(stone, _AWPatternC.rgb, saturate(v)), (float3)2.2);
        #elif defined(AW_LOOK_NEON)
            //  Ein Hauch Farbe an den Kanten; A = die Farbe (Neon, Magenta).
            emission += _AWPatternA.rgb * pow(rim, 4.5) * 0.3;
        #elif defined(AW_LOOK_GALAXY)
            //  Nebel und Sterne FEST IM BILD, aus der Blickrichtung. A, B = die zwei
            //  Nebel, C = wo beide sich treffen, D = Kanten (Galaxy, Nebula).
            float3 dir = normalize(viewPos);
            float2 s = dir.xy / max(-dir.z, 0.2);
            float n1 = awFbm(float3(s * 2.6, time * 0.015));
            float n2 = awFbm(float3(s * 5.5 + 7.3, 2.0 - time * 0.01));
            float3 neb = float3(0.004, 0.003, 0.018);
            neb += _AWPatternA.rgb * pow(smoothstep(0.5, 0.82, n1), 1.5);
            neb += _AWPatternB.rgb * pow(smoothstep(0.55, 0.85, n2), 1.5);
            neb += _AWPatternC.rgb * smoothstep(0.62, 0.8, n1) * smoothstep(0.55, 0.8, n2) * 0.7;

            //  Sterne in fester PIXELgroesse. s haengt am Sichtfeld: ein Stern
            //  fester Groesse in s wurde bei engem Sichtfeld und grossem Bild zum
            //  Fleck. fwidth(s) = s je Pixel - VOR der Schleife, deren if ist
            //  ungleichmaessiger Kontrollfluss. Zu dichte Schichten blenden aus,
            //  statt als Rauschen zu flimmern.
            float2 sPx = fwidth(s);
            float pxS = max(max(sPx.x, sPx.y), 1e-6);
            float3 stars = 0;
            [unroll]
            for (int l = 0; l < 3; l++)
            {
                float scale = l == 0 ? 140.0 : (l == 1 ? 70.0 : 30.0);
                float2 g = s * scale;
                float2 cell = floor(g);
                float h = awHash(float3(cell, l * 13.0));
                if (h > (l == 0 ? 0.86 : (l == 1 ? 0.93 : 0.975)))
                {
                    float cellPx = 1.0 / (pxS * scale);
                    float2 c = float2(awHash(float3(cell, 3.0)), awHash(float3(cell, 5.0))) * 0.6 + 0.2;
                    float d = length(frac(g) - c) * cellPx;
                    float r = min(l == 0 ? 0.55 : (l == 1 ? 0.75 : 1.0), cellPx * 0.2);
                    float core = exp(-d * d / (r * r + 0.2));
                    float halo = l == 2 ? 0.22 * exp(-d / (r * 2.5)) : 0.0;
                    float tw = 0.6 + 0.4 * sin(time * (1.5 + h * 3.0) + h * 40.0);
                    float fade = smoothstep(1.5, 4.0, cellPx);
                    float3 tint = lerp(float3(0.78, 0.86, 1.0), float3(1.0, 0.9, 0.8), awHash(float3(cell, 7.0 + l)));
                    stars += tint * (core + halo) * tw * fade * (l == 0 ? 0.9 : (l == 1 ? 1.2 : 1.7));
                }
            }
            emission += neb + stars + _AWPatternD.rgb * pow(rim, 3.0) * 0.35;
        #elif defined(AW_LOOK_HOLOGRAM)
            //  Durchscheinend, Kanten hell, Linien laufen nach oben. A = Farbe an den
            //  Fuessen, B = am Kopf (Hologram: beide gleich, Aurora: Rosa zu Violett).
            float r = pow(rim, 1.6);
            float scan = 0.72 + 0.28 * step(0.5, frac(world.y * 38.0 - time * 0.6));
            float3 tone = lerp(_AWPatternA.rgb, _AWPatternB.rgb, saturate(-obj.z * 0.5 + 0.5));
            emission += tone * (0.22 + r * 1.1) * scan;
            alpha = 0.34 + r * 0.55;
        #elif defined(AW_LOOK_PEARL)
            //  Perlmutt: A = Grundton, darin weiche Wolken zwischen Rosa und Blau,
            //  zu den Kanten ein Schimmer - nur diese zwei Toene, ein voller
            //  Regenbogen brachte Gruen und Gelb und sah schmutzig aus.
            float n = awFbm(obj * 1.6);
            float3 nacre = lerp(float3(1.0, 0.86, 0.93), float3(0.84, 0.91, 1.0), smoothstep(0.35, 0.65, n));
            albedo = pow(_AWPatternA.rgb * nacre, (float3)2.2);
            float3 irid = lerp(float3(1.0, 0.72, 0.88), float3(0.7, 0.84, 1.0), 0.5 + 0.5 * sin(6.2832 * (rim * 0.9 + n * 0.5)));
            emission += irid * (0.08 + 0.5 * pow(rim, 1.4));
        #endif
        }

        // ── Der Surface Shader ─────────────────────────────────────────────

        struct Input
        {
            float3 awBindPose;
            float3 worldPos;
            float3 worldNormal;
            float3 viewDir;
        };

        void AWLookVertex(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.awBindPose = v.texcoord3.xyz;
        }

        void AWLookSurface(Input IN, inout SurfaceOutputStandard o)
        {
            //  o.Normal bleibt ungesetzt: nur dann sind worldNormal und
            //  viewDir Weltrichtungen.
            float rim = 1.0 - saturate(dot(normalize(IN.worldNormal), normalize(IN.viewDir)));
            float3 viewPos = mul(UNITY_MATRIX_V, float4(IN.worldPos, 1.0)).xyz;

            float3 albedo = _BaseColor.rgb;
            float3 emission = _EmissionColor.rgb;
            float alpha = 1.0;
            AWLookPattern(IN.awBindPose, IN.worldPos, viewPos, rim, _Time.y, albedo, emission, alpha);

            o.Albedo = albedo;
            o.Metallic = _Metallic;
            o.Smoothness = _Smoothness;
            o.Emission = emission;
            o.Alpha = alpha;
        }
        ENDCG
    }

    FallBack Off
}
