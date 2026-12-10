Shader "FigmaUI/TakenPortrait"
{
    Properties { [PerRendererData] _MainTex ("Portrait", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            sampler2D _MainTex;
            Output vert(Input input)
            {
                Output result;
                result.vertex = UnityObjectToClipPos(input.vertex);
                result.uv = input.uv;
                result.color = input.color;
                return result;
            }
            fixed4 frag(Output input) : SV_Target
            {
                fixed4 source = tex2D(_MainTex, input.uv);
                fixed grey = dot(source.rgb, fixed3(0.2126, 0.7152, 0.0722)) * 0.4;
                return fixed4(grey, grey, grey, source.a) * input.color;
            }
            ENDCG
        }
    }
}

