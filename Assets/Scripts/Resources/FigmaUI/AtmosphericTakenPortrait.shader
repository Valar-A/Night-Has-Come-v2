Shader "FigmaUI/AtmosphericTakenPortrait"
{
 Properties { [PerRendererData] _MainTex ("Portrait",2D)="white" {} }
 SubShader {
   Tags { "Queue"="Transparent" "RenderType"="Transparent" }
   Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
   Blend SrcAlpha OneMinusSrcAlpha
   Pass {
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
    struct Pixel { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
    Pixel vert(Vertex v){Pixel p;p.vertex=UnityObjectToClipPos(v.vertex);p.uv=v.uv;p.color=v.color;return p;}
    float4 frag(Pixel p):SV_Target {
     float4 color=tex2D(_MainTex,p.uv);
     float3 rgb=color.rgb;
     #ifndef UNITY_COLORSPACE_GAMMA
     rgb=LinearToGammaSpace(rgb);
     #endif
     float luma=dot(rgb,float3(.2126,.7152,.0722))*.4;
     rgb=luma.xxx;
     #ifndef UNITY_COLORSPACE_GAMMA
     rgb=GammaToLinearSpace(rgb);
     #endif
     return float4(rgb,color.a)*p.color;
    }
    ENDCG
   }
 }
}
