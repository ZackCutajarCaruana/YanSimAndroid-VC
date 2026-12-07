Shader "Unlit/Transparent Colored (Packed) (TextureClip)" {
Properties {
    _MainTex ("Texture", 2D) = "white" {}
    _ClipTex ("Clip mask", 2D) = "white" {}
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
sampler2D _ClipTex;
float4 _ClipRange0;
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
float2 maskUV=(i.pos*_ClipRange0.zw+_ClipRange0.xy)*0.5+0.5; coverage=tex2D(_ClipTex,maskUV).a*step(0,maskUV.x)*step(maskUV.x,1)*step(0,maskUV.y)*step(maskUV.y,1);
return fixed4(tint.rgb,tint.a*selected*coverage);
}
ENDCG
}
}
}
