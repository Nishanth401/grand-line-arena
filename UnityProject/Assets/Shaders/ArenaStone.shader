Shader "Arena/Stone" {
 Properties { _Color("Stone",Color)=(.23,.27,.32,1) }
 SubShader {
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  struct Input {float3 worldPos;};
  fixed4 _Color;
  float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
  float2 random2(float2 p){return float2(hash(p),hash(p+19.7));}
  void surf(Input IN,inout SurfaceOutputStandard o){
   float2 uv=IN.worldPos.xz*1.3;float2 cell=floor(uv);float2 f=frac(uv);float first=8,second=8;
   for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){float2 n=float2(x,y);float d=length(n+random2(cell+n)-f);if(d<first){second=first;first=d;}else second=min(second,d);}
   float crack=smoothstep(.008,.04,second-first);float grain=hash(floor(IN.worldPos.xz*90));float shade=.88+hash(floor(IN.worldPos.xz*.5))*.16;
   o.Albedo=_Color.rgb*shade*(.78+grain*.25)*lerp(.34,1,crack);o.Metallic=.08;o.Smoothness=.12;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
