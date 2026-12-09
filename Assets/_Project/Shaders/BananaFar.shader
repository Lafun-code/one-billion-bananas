// Far banana layer of the mountain (BananaPileVisual.Far.cs): one real banana per instance, drawn with
// Graphics.RenderMeshPrimitives. Per-instance data comes from structured buffers (pile-local position + packed
// cell/tint group, rotation quaternion). Instances whose near cell is drawn by the near system (cell centre within
// _NearCut of the camera, flat) are collapsed. Under-top instances shrink away banana by banana with distance.
// Lit like URP Lit (same BRDF, main light + shadows + SH/reflection GI + fog) so it matches the near bananas.
Shader "BillionBananas/BananaFar"
{
    Properties
    {
        _Brightness ("Brightness", Range(0.5, 1.5)) = 1
        _ShadowLift ("Shadow sample lift toward the light (m)", Range(0, 3)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half _Brightness;
            float _ShadowLift;
        CBUFFER_END

        StructuredBuffer<float4> _BananaPos; // xyz pile-local, w = cellInTile * 16 + tint group
        StructuredBuffer<float4> _BananaRot; // quaternion (x, y, z, w)
        float4 _Tints[8];   // rgb = the kind's Lit _BaseColor
        float4 _Surf[8];    // x = smoothness, y = metallic (same as the near Lit material)
        float4 _Emis[8];    // rgb = the kind's Lit emission
        float _TopCount;    // instances [0, _TopCount) are the top layer; the rest lie under it
        float4 _Thin;       // x = distance where under-top bananas start shrinking away, y = 1 / band
        float4 _TileCell0;  // first near-cell key of this tile (x, z)
        float4 _CamLocal;   // camera, unscaled pile-local
        float4 _PileOrigin;
        float4 _DrawScale;  // stage tween scale (x, y, z)
        float _NearCut;
        float _CellSize;
        float _BananaScale;

        float3 QRot(float4 q, float3 v)
        {
            float3 t = 2.0 * cross(q.xyz, v);
            return v + q.w * t + cross(q.xyz, t);
        }

        float Hash11(uint n)
        {
            n = (n << 13U) ^ n;
            n = n * (n * n * 15731U + 789221U) + 1376312589U;
            return float(n & 0x7fffffffU) / float(0x7fffffff);
        }

        // World position + normal of vertex v of instance iid; returns false when the near system draws it.
        bool Instance(uint iid, float3 posOS, float3 normalOS, out float3 posWS, out float3 normalWS, out uint group)
        {
            float4 p = _BananaPos[iid];
            float4 q = _BananaRot[iid];
            uint packed = (uint)(p.w + 0.5);
            group = packed & 15U;
            uint ci = packed >> 4;
            float2 cc = (_TileCell0.xy + float2(ci % 4U, ci / 4U) + 0.5) * _CellSize;
            float2 dd = cc - _CamLocal.xz;
            float s = _BananaScale;
            if ((float)iid >= _TopCount)
            {
                // Under-top banana: shrinks to nothing at its own random spot of the thinning band, so the far
                // mountain thins out banana by banana instead of whole tiles switching at once.
                float fade = saturate((distance(p.xyz, _CamLocal.xyz) - _Thin.x) * _Thin.y);
                float r = Hash11(iid * 2654435761U + 977U);
                s *= 1.0 - saturate((fade - r * 0.8) * 5.0);
                if (s <= 1e-4) { posWS = 0; normalWS = 0; return false; }
            }
            float3 local = p.xyz + QRot(q, posOS * s);
            posWS = _PileOrigin.xyz + local * _DrawScale.xyz;
            normalWS = QRot(q, normalOS);
            return dot(dd, dd) >= _NearCut * _NearCut;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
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
                uint iid : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half3 albedo : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half3 emission : TEXCOORD4;
                half2 surf : TEXCOORD5; // smoothness, metallic
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 pw, nw;
                uint g;
                if (!Instance(v.iid, v.positionOS.xyz, v.normalOS, pw, nw, g))
                {
                    o.positionCS = float4(2, 2, 2, 1); // behind the near plane: the near system draws it
                    return o;
                }
                o.positionWS = pw;
                o.normalWS = nw;
                o.positionCS = TransformWorldToHClip(pw);
                // Slight per-banana brightness variation (kept small: near bananas have none), dark ends from the
                // vertex colour.
                float h = Hash11(v.iid * 747796405U + (uint)(_TileCell0.x * 131 + _TileCell0.y * 7919));
                half3 tint = _Tints[g].rgb * lerp(0.93, 1.04, h);
                o.albedo = tint * v.color.rgb * _Brightness;
                o.emission = _Emis[g].rgb;
                o.surf = half2(_Surf[g].x, _Surf[g].y);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                // Bananas lie a few cm above the skin, which casts the mountain's shadow; far cascades are too coarse
                // for that gap, so sample the shadow a bit toward the light (no acne from the skin under them).
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS + _MainLightPosition.xyz * _ShadowLift);
                Light light = GetMainLight(shadowCoord);
                // distanceAttenuation is per-object light data (unity_LightData), zero for RenderMeshPrimitives.
                light.distanceAttenuation = 1.0;
                // Same BRDF as URP Lit (the near bananas), so crossing the near/far cut changes nothing visible.
                half3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half alpha = 1.0;
                BRDFData brdf;
                InitializeBRDFData(i.albedo, i.surf.y, half3(0, 0, 0), i.surf.x, alpha, brdf);
                half3 col = GlobalIllumination(brdf, SampleSH(n), 1.0, i.positionWS, n, viewDir);
                col += LightingPhysicallyBased(brdf, light, n, viewDir);
                col += i.emission;
                col = MixFog(col, i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                uint iid : SV_InstanceID;
            };

            float4 Vert(Attributes v) : SV_POSITION
            {
                float3 pw, nw;
                uint g;
                if (!Instance(v.iid, v.positionOS.xyz, v.normalOS, pw, nw, g)) return float4(2, 2, 2, 1);
                return TransformWorldToHClip(pw);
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
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                uint iid : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 pw, nw;
                uint g;
                if (!Instance(v.iid, v.positionOS.xyz, v.normalOS, pw, nw, g)) { o.positionCS = float4(2, 2, 2, 1); return o; }
                o.positionCS = TransformWorldToHClip(pw);
                o.normalWS = nw;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
