Shader "Hidden/Unlit/Transparent Colored (TextureClip)" {
Properties { _MainTex ("Texture", 2D) = "white" {} _ClipTex ("Clip mask", 2D) = "white" {} }
SubShader {
Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 2.0
#include "UnityCG.cginc"
sampler2D _MainTex, _ClipTex;
float4 _ClipRange0;
struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float2 mask:TEXCOORD1; };
v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; o.mask=(v.vertex.xy*_ClipRange0.zw+_ClipRange0.xy)*0.5+0.5; return o; }
fixed4 frag(v2f i):SV_Target { fixed4 c=tex2D(_MainTex,i.uv)*i.color; c.a*=tex2D(_ClipTex,i.mask).a*step(0,i.mask.x)*step(i.mask.x,1)*step(0,i.mask.y)*step(i.mask.y,1); return c; }
ENDCG
}
}
}