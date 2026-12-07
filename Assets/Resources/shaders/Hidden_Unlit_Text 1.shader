Shader "Hidden/Unlit/Text 1" {
Properties { _MainTex ("Texture", 2D) = "white" {} }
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
float4 _ClipRange0, _ClipArgs0;
struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float2 pos:TEXCOORD1; };
v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; o.pos=v.vertex.xy; return o; }
fixed4 frag(v2f i):SV_Target { fixed4 c=fixed4(1,1,1,tex2D(_MainTex,i.uv).a)*i.color;
float2 q0=float2(i.pos.x*_ClipArgs0.w-i.pos.y*_ClipArgs0.z,i.pos.x*_ClipArgs0.z+i.pos.y*_ClipArgs0.w)*_ClipRange0.zw+_ClipRange0.xy; float2 f0=(1-abs(q0))*_ClipArgs0.xy; c.a*=saturate(min(f0.x,f0.y));
return c; }
ENDCG
}
}
}