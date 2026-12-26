Shader "MarkStone/Cinematic" {
 Properties { _MainTex("Source",2D)="white"{} _Sharpen("Sharpen",Float)=.25 }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex; float4 _MainTex_TexelSize; half _Sharpen;
   fixed4 frag(v2f_img i):SV_Target {
    float2 t=_MainTex_TexelSize.xy;
    half3 c=tex2D(_MainTex,i.uv).rgb;
    half3 blur=(tex2D(_MainTex,i.uv+float2(t.x,0)).rgb+tex2D(_MainTex,i.uv-float2(t.x,0)).rgb
               +tex2D(_MainTex,i.uv+float2(0,t.y)).rgb+tex2D(_MainTex,i.uv-float2(0,t.y)).rgb)*.25;
    c=saturate(c+(c-blur)*_Sharpen);
    c=lerp(c,c*c*(3-2*c),.28);                       // contrast
    half l=dot(c,half3(.299,.587,.114));
    c=lerp(l.xxx,c,.90);                             // slightly muted, military look
    c*=lerp(half3(.94,.99,1.06),half3(1.06,1.01,.93),l); // cool shadows, warm lights
    float2 d=i.uv-.5;
    c*=1-dot(d,d)*.42;                               // vignette
    return fixed4(saturate(c),1);
   }
   ENDCG
  }
 }
}
