Shader "Arena/VideoAdditive" {
 Properties { _MainTex("Video",2D)="black"{} _Color("Tint",Color)=(1,1,1,1) }
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha One ZWrite Off Cull Off
 Pass { CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; fixed4 _Color;
 fixed4 frag(v2f_img i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv);float l=max(c.r,max(c.g,c.b));float edge=pow(saturate(1-length((i.uv-.5)*2)),1.5);float mask=smoothstep(.5,.92,l)*edge;return fixed4(c.rgb*_Color.rgb,mask*_Color.a);}
 ENDCG }
 }
}
