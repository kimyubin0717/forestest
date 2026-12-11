Shader "Hidden/Forest/ItemSticker"
{
    Properties { _MainTex ("Item", 2D) = "white" {} _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Tint, _UVBounds;
            float2 _Step;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            float Alpha(float2 uv)
            {
                float inside=step(_UVBounds.x,uv.x)*step(uv.x,_UVBounds.z)*step(_UVBounds.y,uv.y)*step(uv.y,_UVBounds.w);
                return tex2D(_MainTex,clamp(uv,_UVBounds.xy,_UVBounds.zw)).a*inside;
            }
            float Dilate(float2 uv,float radius)
            {
                float a=0;
                [unroll] for(int y=-1;y<=1;y++) [unroll] for(int x=-1;x<=1;x++)
                    a=max(a,Alpha(uv+float2(x,y)*_Step*radius));
                return a;
            }
            float4 frag(v2f i):SV_Target
            {
                float4 item=tex2D(_MainTex,i.uv);
                float cream=Dilate(i.uv,1.15), edge=Dilate(i.uv,1.9);
                float3 ink=float3(.22,.15,.09), paper=float3(1,.97,.87);
                float3 col=lerp(ink,paper,cream);
                col=lerp(col,item.rgb,item.a);
                return float4(col*_Tint.rgb,max(item.a,edge)*_Tint.a);
            }
            ENDCG
        }
    }
}
