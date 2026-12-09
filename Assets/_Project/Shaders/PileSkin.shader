// Banana mountain skin (BananaPileVisual): world-space triplanar banana-clutter texture at two scales (no UVs, no
// stretching on steep flanks), bumped from the texture's brightness, tinted by vertex colour (dark "shadow between
// bananas" near the camera, ripeness patches far away). Main light + shadows + SH ambient + fog.
Shader "BillionBananas/PileSkin"
{
    Properties
    {
        _BaseMap ("Banana clutter", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _TileMetres ("Tile size (m)", Float) = 2.6
        _MacroMetres ("Macro tile size (m)", Float) = 11
        _MacroStrength ("Macro mix", Range(0, 1)) = 0.35
        _Bump ("Bump strength", Range(0, 4)) = 1.4
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _TileMetres;
            float _MacroMetres;
            half _MacroStrength;
            half _Bump;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half3 Triplanar(float3 pos, float3 w, float tile, float rot)
            {
                float3 p = pos / tile;
                float s = sin(rot), c = cos(rot);
                float2 xz = float2(c * p.x - s * p.z, s * p.x + c * p.z);
                half3 tx = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.zy).rgb;
                half3 ty = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, xz).rgb;
                half3 tz = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.xy + 0.37).rgb;
                return tx * w.x + ty * w.y + tz * w.z;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 w = pow(abs(n), 4.0);
                w /= (w.x + w.y + w.z);

                half3 micro = Triplanar(i.positionWS, w, _TileMetres, 0.0);
                half3 macro = Triplanar(i.positionWS, w, _MacroMetres, 0.9);
                half3 albedo = lerp(micro, micro * (0.55 + macro * 0.9), _MacroStrength);
                // Vertex alpha: 1 = textured (far, the skin stands in for bananas), 0 = near the camera, where the
                // skin only fills the gaps between real bananas: plain shadow colour, no painted fake bananas.
                half texMix = i.color.a;
                albedo = lerp(half3(0.34, 0.25, 0.07), albedo, texMix);
                albedo *= _BaseColor.rgb * i.color.rgb;

                // Surface-gradient bump from the texture brightness (bananas raised, gaps sunk).
                float hgt = dot(micro, half3(0.3, 0.59, 0.11)) * texMix;
                float3 dpdx = ddx(i.positionWS), dpdy = ddy(i.positionWS);
                float dhdx = ddx(hgt), dhdy = ddy(hgt);
                float3 r1 = cross(dpdy, n), r2 = cross(n, dpdx);
                float det = dot(dpdx, r1);
                if (abs(det) > 1e-10)
                {
                    float3 grad = sign(det) * (dhdx * r1 + dhdy * r2);
                    n = normalize(abs(det) * n - grad * _Bump * 0.1);
                }

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                half ndl = saturate(dot(n, light.direction));
                half3 col = albedo * light.color * (ndl * light.shadowAttenuation * light.distanceAttenuation);
                col += albedo * SampleSH(n);
                col = MixFog(col, i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 Vert(Attributes v) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - positionWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                return half4(normalize(i.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
