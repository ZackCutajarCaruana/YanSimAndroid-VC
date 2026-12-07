Shader "Hidden/Unlit/Transparent Packed 3" {
Properties {
    _MainTex ("Texture", 2D) = "white" {}
    
}
SubShader {
Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 2.0
#include "UnityCG.cginc"
sampler2D _MainTex;
float4 _MainTex_ST;
float4 _ClipRange0, _ClipArgs0;
float4 _ClipRange1, _ClipArgs1;
float4 _ClipRange2, _ClipArgs2;
struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; float2 pos:TEXCOORD1; };
v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=TRANSFORM_TEX(v.uv,_MainTex); o.color=v.color; o.pos=v.vertex.xy; return o; }
fixed4 frag(v2f i):SV_Target {
// NGUI encodes the glyph channel with a 0.51 offset on a 0.49-scaled tint.
float4 channels=step(0.5,i.color);
float4 tint=saturate((i.color-channels*0.51)/0.49);
float4 glyphSample=tex2D(_MainTex,i.uv);
float selected=saturate(dot(glyphSample,channels));
float coverage=1.0;
float2 q0=float2(i.pos.x*_ClipArgs0.w-i.pos.y*_ClipArgs0.z,i.pos.x*_ClipArgs0.z+i.pos.y*_ClipArgs0.w)*_ClipRange0.zw+_ClipRange0.xy; float2 f0=(1-abs(q0))*_ClipArgs0.xy; coverage*=saturate(min(f0.x,f0.y));
float2 q1=float2(i.pos.x*_ClipArgs1.w-i.pos.y*_ClipArgs1.z,i.pos.x*_ClipArgs1.z+i.pos.y*_ClipArgs1.w)*_ClipRange1.zw+_ClipRange1.xy; float2 f1=(1-abs(q1))*_ClipArgs1.xy; coverage*=saturate(min(f1.x,f1.y));
float2 q2=float2(i.pos.x*_ClipArgs2.w-i.pos.y*_ClipArgs2.z,i.pos.x*_ClipArgs2.z+i.pos.y*_ClipArgs2.w)*_ClipRange2.zw+_ClipRange2.xy; float2 f2=(1-abs(q2))*_ClipArgs2.xy; coverage*=saturate(min(f2.x,f2.y));
return fixed4(tint.rgb,tint.a*selected*coverage);
}
ENDCG
}
}
}
