// Bubbling Bubble: the one shared toon shader (ADR 0003, Tickets #49 and #128).
// Every gameplay material uses it; Environment kits change its parameters and palette, never the shader.
//
// Pass 1 (UniversalForward): palette colour, two-tone toon light from the main light, a soft rim,
//                            and optional strata bands (blocking Relief).
//                            Planet surface (_PLANET_SURFACE): colour from one palette swatch instead of the mesh UVs, and
//                            strata bands by distance from the Planet centre, so it works on a baked Planet (#44) that has no UVs.
//                            Grass patches (_GRASS_PATCHES): patches of grass drawn from a field over the Planet's directions
//                            (Assets/Art/Grass/Shaders/GrassPatches.hlsl, written by tools/blender/grass_kit.py), so they
//                            drape over any Planet mesh and its Relief. Bare ground between them is the surface swatch.
//                            _PatchRotation (a quaternion, #52) turns the field, so each Level's Planet shows its own patches.
//                            Gloss (#51): a crisp toon highlight from the main light, for the rubber Bubble (strength 0: none).
//                            Flash (#51): lerps the lit colour to a flash colour, for the player's invulnerability blink.
// Pass 2 (SRPDefaultUnlit):  the inverted-hull outline. Front faces culled, vertices pushed out along
//                            the normal. Turn it off per material with Material.SetShaderPassEnabled.
// Pass 3 (DepthOnly):        for a depth prepass, when the renderer needs one.
//
// Mobile: one texture (the palette atlas), no shadows, no extra lights, no transparency.
// The grass patch field is a fixed loop of GRASS_PATCH_LOBES dot products per ground pixel (48 today).
// SRP Batcher compatible: every material property is in the UnityPerMaterial buffer.
Shader "Bubbling/Toon"
{
    Properties
    {
        [MainTexture][NoScaleOffset] _BaseMap ("Palette atlas", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)

        [Header(Toon light)]
        _ShadeColor ("Shade tint", Color) = (0.62, 0.66, 0.86, 1)
        _ShadeStep ("Shade step (N dot L)", Range(-1, 1)) = 0.0
        _ShadeSoftness ("Shade softness", Range(0.001, 0.5)) = 0.04
        _RimColor ("Rim colour", Color) = (1, 1, 1, 1)
        _RimStrength ("Rim strength", Range(0, 1)) = 0.12

        [Header(Gloss highlight for rubber Bubbles)]
        _GlossColor ("Gloss colour", Color) = (1, 1, 1, 1)
        _GlossStrength ("Gloss strength", Range(0, 1)) = 0
        _GlossStep ("Gloss size (N dot H)", Range(0.5, 1)) = 0.96
        _GlossSoftness ("Gloss softness", Range(0.001, 0.1)) = 0.008

        [Header(Flash for the invulnerability blink)]
        _FlashColor ("Flash colour", Color) = (1, 1, 1, 1)
        _FlashAmount ("Flash amount", Range(0, 1)) = 0

        [Header(Strata bands for blocking Relief)]
        _BandColor ("Band tint", Color) = (0.72, 0.6, 0.6, 1)
        _BandStrength ("Band strength", Range(0, 1)) = 0
        _BandsPerUnit ("Bands per unit (object height)", Float) = 2.5

        [Header(Planet surface for Planet meshes)]
        [Toggle(_PLANET_SURFACE)] _PlanetSurface ("Planet surface (swatch colour, bands by radius)", Float) = 0
        _SurfaceUV ("Surface swatch UV (xy)", Vector) = (0.0625, 0.0625, 0, 0)

        [Header(Grass patches for the Planet ground)]
        [Toggle(_GRASS_PATCHES)] _GrassPatches ("Grass patches", Float) = 0
        _PatchUV ("Patch swatch UV (xy body, zw core)", Vector) = (0.1875, 0.0625, 0.0625, 0.0625)
        _PatchEdgeUV ("Patch edge swatch UV (xy)", Vector) = (0.3125, 0.0625, 0, 0)
        _PatchThreshold ("Patch edge (field level)", Range(0.1, 1)) = 0.5
        _PatchEdgeWidth ("Patch edge band (field units)", Range(0, 0.5)) = 0.1
        _PatchCoreLevel ("Patch core (field level)", Range(0.5, 3)) = 1.6
        _PatchRotation ("Patch field rotation (quaternion xyzw)", Vector) = (0, 0, 0, 1)

        [Header(Outline)]
        _OutlineColor ("Outline colour", Color) = (0.12, 0.2, 0.1, 1)
        _OutlineWidth ("Outline width (world units)", Range(0, 0.3)) = 0.06
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadeColor;
            half _ShadeStep;
            half _ShadeSoftness;
            half4 _RimColor;
            half _RimStrength;
            half4 _GlossColor;
            half _GlossStrength;
            half _GlossStep;
            half _GlossSoftness;
            half4 _FlashColor;
            half _FlashAmount;
            half4 _BandColor;
            half _BandStrength;
            float _BandsPerUnit;
            float4 _SurfaceUV;
            float4 _PatchUV;
            float4 _PatchEdgeUV;
            half _PatchThreshold;
            half _PatchEdgeWidth;
            half _PatchCoreLevel;
            float4 _PatchRotation;
            half4 _OutlineColor;
            float _OutlineWidth;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        ENDHLSL

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _PLANET_SURFACE
            #pragma shader_feature_local _GRASS_PATCHES

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #if defined(_GRASS_PATCHES)
            #include "Assets/Art/Grass/Shaders/GrassPatches.hlsl"
            #endif

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float heightOS : TEXCOORD3;
                #if defined(_GRASS_PATCHES)
                float3 positionOS : TEXCOORD4;
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                #if defined(_PLANET_SURFACE)
                // Distance from the Planet centre in world units: bands follow the Relief's height, whatever the mesh scale.
                output.heightOS = distance(position.positionWS, TransformObjectToWorld(float3(0, 0, 0)));
                #else
                output.heightOS = input.positionOS.y;
                #endif
                #if defined(_GRASS_PATCHES)
                output.positionOS = input.positionOS.xyz;
                #endif
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #if defined(_PLANET_SURFACE)
                float2 uv = _SurfaceUV.xy;
                #else
                float2 uv = input.uv;
                #endif
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;

                #if defined(_GRASS_PATCHES)
                // Grass patches over bare ground: a dark edge band, the body, and a lighter core where the field is high.
                float3 patchDirection = normalize(input.positionOS);
                float3 t = 2.0 * cross(_PatchRotation.xyz, patchDirection);
                patchDirection += (_PatchRotation.w * t) + cross(_PatchRotation.xyz, t);
                float field = GrassPatchField(patchDirection);
                float aa = max(fwidth(field), 1e-4);
                half patch = smoothstep(_PatchThreshold - aa, _PatchThreshold + aa, field);
                half body = smoothstep(_PatchThreshold + _PatchEdgeWidth - aa, _PatchThreshold + _PatchEdgeWidth + aa, field);
                half core = smoothstep(_PatchCoreLevel - aa, _PatchCoreLevel + aa, field);
                half3 edgeColour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, _PatchEdgeUV.xy).rgb;
                half3 bodyColour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, _PatchUV.xy).rgb;
                half3 coreColour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, _PatchUV.zw).rgb;
                half3 grass = lerp(edgeColour, lerp(bodyColour, coreColour, core), body);
                albedo = lerp(albedo, grass, patch);
                #endif

                albedo *= _BaseColor.rgb;

                // Strata bands: alternating stripes along the object's height (blocking Relief only).
                half band = step(0.5h, frac(input.heightOS * _BandsPerUnit));
                albedo = lerp(albedo, albedo * _BandColor.rgb, band * _BandStrength);

                float3 normalWS = normalize(input.normalWS);
                Light light = GetMainLight();
                half ndotl = dot(normalWS, light.direction);
                half lit = smoothstep(_ShadeStep - _ShadeSoftness, _ShadeStep + _ShadeSoftness, ndotl);
                half3 colour = albedo * lerp(_ShadeColor.rgb, half3(1, 1, 1), lit) * light.color;

                float3 viewWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                half rim = pow(1.0h - saturate(dot(normalWS, viewWS)), 4.0h);
                colour += _RimColor.rgb * (rim * _RimStrength * lit);

                // Gloss: a hard-edged Blinn highlight, only on the lit side.
                half ndoth = saturate(dot(normalWS, normalize(light.direction + viewWS)));
                half gloss = smoothstep(_GlossStep - _GlossSoftness, _GlossStep + _GlossSoftness, ndoth);
                colour = lerp(colour, _GlossColor.rgb, gloss * lit * _GlossStrength);

                colour = lerp(colour, _FlashColor.rgb, _FlashAmount);
                return half4(colour, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                positionWS += normalWS * _OutlineWidth;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(_OutlineColor.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half Frag(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
