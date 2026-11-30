// Title planet (user 2026-11-26: the rotating picture "shook"). IMGUI snaps a rotated quad to whole pixels every
// frame, so a slow spin jitters. This draws a fixed quad and rotates the texture coordinates instead.
// The quad is drawn 1.4142x larger than the icon so the rotated square never clips; outside the texture is transparent.
Shader "Hidden/Forest/SpinningIcon"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _Angle ("Angle (radians)", Float) = 0 _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Angle; float4 _Tint;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float s, c; sincos(_Angle, s, c);
                float2 d = (i.uv - 0.5) * 1.41421356;
                float2 uv = float2(c * d.x - s * d.y, s * d.x + c * d.y) + 0.5;
                float inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                float4 col = tex2Dgrad(_MainTex, uv, ddx(i.uv) * 1.41421356, ddy(i.uv) * 1.41421356) * _Tint;
                col.a *= inside;
                return col;
            }
            ENDCG
        }
    }
}
