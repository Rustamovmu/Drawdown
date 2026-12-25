Shader "Film/Mix" {
 Properties { _MainTex("",2D)="black"{} _Dark("",2D)="black"{} _Bright("",2D)="white"{} _Share("",Float)=1 }
 SubShader { Cull Off ZWrite Off ZTest Always
  HLSLINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex,_Dark,_Bright; float _Share;
  struct v { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
  v Vert(appdata_img i){ v o; o.p=UnityObjectToClipPos(i.vertex); o.uv=i.texcoord; return o; }
  ENDHLSL
  Pass { Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   float4 Frag(v i):SV_Target { return float4(tex2D(_MainTex,i.uv).rgb,_Share); }
   ENDHLSL }
  Pass { HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   float4 Frag(v i):SV_Target { float3 b=tex2D(_Dark,i.uv).rgb, w=tex2D(_Bright,i.uv).rgb; return float4(b+tex2D(_MainTex,i.uv).rgb*saturate(w-b),1); }
   ENDHLSL }
 } }
