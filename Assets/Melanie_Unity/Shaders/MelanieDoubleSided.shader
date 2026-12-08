// Built-in Render Pipeline only. URP/HDRP use their native Lit shaders instead.
Shader "Melanie/Double Sided Standard"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo (RGB), Opacity (A)", 2D) = "white" {}
        _Metallic ("Metallic", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _GlossMapScale ("Smoothness Map Scale", Range(0,1)) = 1
        _MetallicGlossMap ("Metallic (R), Smoothness (A)", 2D) = "white" {}
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 1
        [HideInInspector] _Mode ("Mode", Float) = 0
        [HideInInspector] _SrcBlend ("Source Blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination Blend", Float) = 0
        [HideInInspector] _ZWrite ("Depth Write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull Off
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows keepalpha
        #pragma shader_feature_local _NORMALMAP
        #pragma shader_feature_local _METALLICGLOSSMAP
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _MetallicGlossMap, _BumpMap;
        fixed4 _Color;
        half _Metallic, _Glossiness, _GlossMapScale, _BumpScale;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;
            #ifdef _METALLICGLOSSMAP
                fixed4 packed = tex2D(_MetallicGlossMap, IN.uv_MainTex);
                o.Metallic = packed.r;
                o.Smoothness = packed.a * _GlossMapScale;
            #else
                o.Metallic = _Metallic;
                o.Smoothness = _Glossiness;
            #endif
            #ifdef _NORMALMAP
                o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            #else
                o.Normal = half3(0,0,1);
            #endif
            o.Normal *= IN.facing >= 0 ? 1 : -1;
            o.Occlusion = 1;
        }
        ENDCG
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            Blend Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Mode;
            struct ShadowOutput
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
            };
            ShadowOutput vertShadow(appdata_base v)
            {
                ShadowOutput o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }
            float4 fragShadow(ShadowOutput i) : SV_Target
            {
                // Shadows use cutout opacity to preserve strand/cornea silhouettes.
                if (_Mode > 0.5) clip(tex2D(_MainTex, i.uv).a * _Color.a - 0.5);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    FallBack Off
}
