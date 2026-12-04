Shader "Toon/Lighted Outline Overlay Multiple Textures" {
	Properties {
		_Color ("Main Color", Vector) = (0.5,0.5,0.5,1)
		_OutlineColor ("Outline Color", Vector) = (0,0,0,1)
		_Outline ("Outline width", Range(0.002, 0.03)) = 0.005
		_MainTex ("Base (RGB)", 2D) = "white" {}
		_Ramp ("Toon Ramp (RGB)", 2D) = "gray" {}
		_OverlayTex ("Overlay Texture (RGBA)", 2D) = "white" {}
		_BlendAmount ("Blend Amount", Range(0, 1)) = 1
		_OverlayTex1 ("Overlay Texture 1 (RGBA)", 2D) = "white" {}
		_BlendAmount1 ("Blend Amount 1", Range(0, 1)) = 1
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200
		CGPROGRAM
		#pragma surface surf Standard
		#pragma target 3.0

		sampler2D _MainTex;
		sampler2D _OverlayTex;
		sampler2D _OverlayTex1;
		fixed4 _Color;
		fixed _BlendAmount;
		fixed _BlendAmount1;

		struct Input {
			float2 uv_MainTex;
			float2 uv_OverlayTex;
			float2 uv_OverlayTex1;
		};

		void surf(Input IN, inout SurfaceOutputStandard o) {
			fixed4 baseColor = tex2D(_MainTex, IN.uv_MainTex) * _Color;
			fixed4 overlay = tex2D(_OverlayTex, IN.uv_OverlayTex);
			fixed4 overlay1 = tex2D(_OverlayTex1, IN.uv_OverlayTex1);
			baseColor.rgb = lerp(baseColor.rgb, overlay.rgb, saturate(_BlendAmount) * overlay.a);
			baseColor.rgb = lerp(baseColor.rgb, overlay1.rgb, saturate(_BlendAmount1) * overlay1.a);
			o.Albedo = baseColor.rgb;
			o.Alpha = baseColor.a;
		}
		ENDCG
	}
	Fallback "Toon/Lighted"
}
