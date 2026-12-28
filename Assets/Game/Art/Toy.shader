// Painted toy: flat vertex colors, one hard light band, a small lacquer highlight and optional wood grain.
// Vertex color rgb is the paint (sRGB), alpha is how much wood grain shows.
Shader "Game/Toy"
{
    Properties
    {
        _Tint ("Tint (alpha is how much)", Color) = (1, 1, 1, 0)
        _Grain ("Grain", Range(0, 1)) = 1
        _Fade ("Visible", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Grain;
            half _Fade;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing

            struct Input { float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varying { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 local : TEXCOORD2; half4 color : COLOR; };

            Varying Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varying o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.local = v.position.xyz;
                o.color = v.color;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            // Growth rings round the axis, which show as circles on top and long lines down the sides.
            half Grain(float3 p)
            {
                float r = length(p.xz) + 0.05 * Noise(p.xz * 5) + 0.03 * Noise(float2(atan2(p.z, p.x) * 4, p.y * 1.5));
                float rings = sin(r * 95);
                float lines = Noise(float2(atan2(p.z, p.x) * 9, p.y * 1.3)) * 2 - 1;
                return smoothstep(0.1, 0.8, rings) * 0.6 + smoothstep(0.2, 0.7, lines) * 0.4;
            }

            half4 Frag(Varying i) : SV_Target
            {
                static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                uint2 pixel = uint2(i.clip.xy) % 4;
                clip(_Fade - (bayer[pixel.y * 4 + pixel.x] + 0.5) / 16);

                float3 n = normalize(i.normal);
                half3 paint = SRGBToLinear(i.color.rgb);
                paint = lerp(paint, _Tint.rgb, _Tint.a);
                paint *= 1 - 0.3 * Grain(i.local) * i.color.a * _Grain;

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half facing = dot(n, sun.direction);
                half lit = smoothstep(0.02, 0.12, facing) * sun.shadowAttenuation;
                // Shade leans to violet, so shadows on green stay rich instead of going black.
                half3 shade = paint * half3(0.42, 0.40, 0.58);
                half3 color = lerp(shade, paint * half3(1.05, 1.0, 0.93), lit);
                color *= lerp(0.86, 1.06, saturate(n.y * 0.5 + 0.5));

                float3 h = normalize(sun.direction + GetWorldSpaceNormalizeViewDir(i.world));
                color += smoothstep(0.965, 0.985, dot(n, h)) * lit * 0.16;
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            float3 _LightDirection;
            struct Input { float4 position : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Input v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 world = TransformObjectToWorld(v.position.xyz);
                float4 clip = TransformWorldToHClip(ApplyShadowBias(world, TransformObjectToWorldNormal(v.normal), _LightDirection));
                return ApplyShadowClamping(clip);
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Input { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Input v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.position.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
