Shader "Arena/Glow" {
 Properties {
  _Color ("Color", Color) = (1,1,1,1)
  _Softness ("Softness", Range(0,1)) = 0.15
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Blend SrcAlpha One
  ZWrite Off
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
   struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   fixed4 _Color; float _Softness;
   v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
   fixed4 frag(v2f i):SV_Target {
    float2 d=abs(i.uv-.5)*2.0;
    float edge=pow(saturate(1-max(d.x,d.y)),1.0+_Softness*6.0);
    return fixed4(_Color.rgb, _Color.a*edge);
   }
   ENDCG
  }
 }
}
