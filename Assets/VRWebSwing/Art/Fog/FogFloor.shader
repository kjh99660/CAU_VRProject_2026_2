// Drifting gray fog for the kill floor. Unlit, transparent, procedural noise in world XZ (scaling never stretches it).
// Meant for the stacked slices built by the FogVolume component: uv.x = slice height in the volume (0 bottom, 1 top),
// vertex alpha = that slice's share of the total opacity. Lower slices are dense, upper slices thin into wisps, and
// each height drifts differently, so buildings sink into it gradually. Far away it becomes an even haze that hides
// the floor's edge; right next to the eyes it thins out so falling into it never shows a hard sheet.
Shader "VRWebSwing/FogFloor"
{
    Properties
    {
        _ColorDeep("Deep color", Color) = (0.42, 0.44, 0.47, 1)
        _ColorLight("Light color", Color) = (0.72, 0.74, 0.77, 1)
        _Opacity("Opacity multiplier", Range(0, 2)) = 1
        _NoiseScale("Cloud size (smaller = bigger clouds)", Float) = 0.03
        _Scroll("Drift speed (XZ, per second)", Vector) = (0.012, 0.02, 0, 0)
        _Coverage("Coverage at the bottom (lower = more fog)", Range(0, 1)) = 0.15
        _TopThinning("Extra thinning toward the top", Range(0, 1)) = 0.55
        _Softness("Edge softness", Range(0.01, 0.5)) = 0.25
        _HazeDistance("Distance (m) where fog becomes solid haze", Float) = 160
        _NearFade("Distance (m) over which fog thins near the eyes", Float) = 6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "FogFloor"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float height : TEXCOORD1;
                half sliceAlpha : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            CBUFFER_START(UnityPerMaterial)
                half4 _ColorDeep, _ColorLight;
                half _Opacity, _Coverage, _TopThinning, _Softness;
                float _NoiseScale, _HazeDistance, _NearFade;
                float4 _Scroll;
            CBUFFER_END
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float ValueNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }
            float Fbm(float2 p)
            {
                float sum = 0, amplitude = 0.5;
                for (int i = 0; i < 4; ++i) { sum += amplitude * ValueNoise(p); p = p * 2.03 + 7.1; amplitude *= 0.5; }
                return sum / 0.9375;
            }
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.height = input.uv.x;
                output.sliceAlpha = input.color.a;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 ws = input.positionWS;
                float h = input.height;
                float2 p = ws.xz * _NoiseScale + h * 3.7; // each slice samples a shifted pattern: reads as volume
                float2 drift = _Time.y * _Scroll.xy * (1 + h);
                float n = Fbm(p + drift) * 0.65 + Fbm(p * 1.9 - drift * 0.6 + 17.3) * 0.35;
                float threshold = _Coverage + h * _TopThinning;
                float cover = smoothstep(threshold - _Softness, threshold + _Softness, n);
                float distanceToEye = distance(GetCameraPositionWS(), ws);
                float haze = saturate(distanceToEye / max(_HazeDistance, 1));
                haze *= haze;
                float alpha = input.sliceAlpha * lerp(cover, 1, haze) * _Opacity * saturate(distanceToEye / max(_NearFade, 0.01));
                half3 color = lerp(_ColorDeep.rgb, _ColorLight.rgb, saturate(lerp(n * 0.6 + h * 0.4, 0.6, haze)));
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
