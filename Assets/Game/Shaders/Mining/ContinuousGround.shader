Shader "Forest/Continuous Ground"
{
    Properties
    {
        _BaseColor("Shallow soil",Color)=(.52,.34,.2,1)
        _DeepColor("Deep soil",Color)=(.11,.09,.075,1)
        _CutColor("Excavated soil",Color)=(.30,.17,.085,1)
        _SurfaceY("Surface world height",Float)=1
        _DepthRange("Darkening depth",Float)=23
        _BaseMap("Texture",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor,_DeepColor,_CutColor; float _SurfaceY,_DepthRange;
            CBUFFER_END
            // Auto-dig cinematic: the finished cavern is hidden below a descending soil plane (globals, off by default).
            float _ForestRevealOn, _ForestRevealY;
            struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
            struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half2 cavity:TEXCOORD2;};
            V Vert(A a){V o;o.positionWS=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.cavity=half2(lerp(1,a.color.r,a.color.a),a.color.g*a.color.a);return o;}
            half3 Diffuse(Light light,half3 normal)
            {return light.color*saturate(dot(normal,light.direction))*light.distanceAttenuation*light.shadowAttenuation;}
            half4 Frag(V i):SV_Target
            {
                if(_ForestRevealOn>.5)clip(i.positionWS.y-_ForestRevealY);
                half t=saturate((_SurfaceY-i.positionWS.y)/max(_DepthRange,.01));
                half3 baseSoil=lerp(_BaseColor.rgb,_DeepColor.rgb,t);
                half3 cutSoil=lerp(_CutColor.rgb,_DeepColor.rgb,t);
                half3 soil=lerp(baseSoil,cutSoil,i.cavity.y);half3 n=normalize(i.normalWS);
                half ambientOcclusion=saturate(i.cavity.x);
                half directOcclusion=lerp(.5,1,ambientOcclusion);
                half grain=frac(sin(dot(floor(i.positionWS*20),float3(12.9898,78.233,37.719)))*43758.5453);
                soil*=lerp(.92,1.06,grain);
                half3 illumination=max(SampleSH(n)*.35,half3(.035,.032,.028))*ambientOcclusion;
                illumination+=Diffuse(GetMainLight(TransformWorldToShadowCoord(i.positionWS)),n)*directOcclusion;
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData=(InputData)0;inputData.positionWS=i.positionWS;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                uint count=GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    illumination+=Diffuse(GetAdditionalLight(lightIndex,i.positionWS),n)*directOcclusion;
                LIGHT_LOOP_END
                #endif
                return half4(soil*illumination,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
