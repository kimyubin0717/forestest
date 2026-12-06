Shader "Forest/Golden Hour Sun Shafts"
{
    Properties { _Density("Scattering density", Range(0,0.04)) = 0.006 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off Blend One One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Density;
            CBUFFER_END
            float _ForestSunShaftStrength;
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_ForestSunShaftStrength < 0.001) return 0;
                float2 uv = input.texcoord;
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 surface = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 delta = surface - _WorldSpaceCameraPos;
                float lengthToSurface = length(delta);
                float3 ray = delta / max(lengthToSurface, 0.001);
                float distance = min(lengthToSurface, 55.0);
                Light sun = GetMainLight();
                // Fixed world-space samples stay still when paused; shadows stop shafts at trees and roofs.
                float alignment = saturate(dot(ray, sun.direction));
                float phase = 0.12 + 0.7 * pow(alignment, 8);
                float jitter = frac(sin(dot(floor(input.positionCS.xy), float2(12.9898,78.233))) * 43758.5453);
                float stepSize = distance / 16.0;
                float sum = 0;
                [unroll] for (int i=0; i<16; i++)
                {
                    float travel = (i + jitter) * stepSize;
                    float3 p = _WorldSpaceCameraPos + ray * travel;
                    float heightFade = smoothstep(-0.2, 2.5, p.y) * (1 - smoothstep(20, 42, p.y));
                    float shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    sum += shadow * heightFade * exp(-travel * _Density) * stepSize;
                }
                return half4(sun.color * sum * _Density * phase * _ForestSunShaftStrength, 0);
            }
            ENDHLSL
        }
    }
}
