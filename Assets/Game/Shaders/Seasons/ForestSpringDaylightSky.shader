Shader "Forest/Spring Daylight Sky"
{
    Properties
    {
        _Exposure("Exposure", Range(0.5, 1.5)) = 1
        [HideInInspector] _Daylight("Daylight", Range(0, 1)) = 1
        [HideInInspector] _WarmHorizon("Warm horizon", Range(0, 1)) = 0
        [HideInInspector] _SunDirection("Sun direction", Vector) = (0.32, 0.72, -0.62, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SunDirection;
                half _Exposure;
                half _Daylight;
                half _WarmHorizon;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.direction = positionOS.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 weight = frac(p);
                weight = weight * weight * (3.0 - 2.0 * weight);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), weight.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), weight.x), weight.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float altitude = saturate(ray.y);
                half gradient = 1.0 - exp2(-8.0 * altitude);
                half3 horizon = lerp(half3(0.49, 0.75, 0.87), half3(0.57, 0.60, 0.60), _WarmHorizon);
                half3 blue = lerp(horizon, half3(0.040, 0.265, 0.76), gradient);
                half3 night = lerp(half3(0.002, 0.004, 0.010), half3(0.004, 0.010, 0.026), gradient);
                half3 sky = lerp(night, blue, _Daylight);
                half cloudBand = smoothstep(0.04, 0.15, altitude) * (1 - smoothstep(0.65, 0.93, altitude));
                if (cloudBand * _Daylight > 0.01)
                {
                    float2 p = ray.xz / (altitude + 0.42) * float2(2.8, 3.6) + float2(4.0, 1.3);
                    float body = 0.57 * Noise(p) + 0.28 * Noise(p * 2.2 + 13.0) + 0.15 * Noise(p * 5.1 + 3.0);
                    half cover = smoothstep(0.59, 0.76, body) * cloudBand * _Daylight;
                    half3 cloud = lerp(half3(0.69, 0.79, 0.88), half3(1.15, 1.03, 0.88), smoothstep(0.53, 0.76, body));
                    sky = lerp(sky, cloud, cover * 0.88);
                }
                float facing = dot(ray, normalize(_SunDirection.xyz));
                half sun = smoothstep(0.99955, 0.99987, facing);
                half halo = smoothstep(0.967, 1.0, facing) * 0.11;
                sky += half3(1.24, 0.96, 0.62) * (sun + halo) * _Daylight;
                return half4(sky * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
