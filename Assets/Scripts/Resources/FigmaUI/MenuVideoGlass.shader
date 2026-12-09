Shader "NightHasCome/MenuVideoGlass"
{
    Properties
    {
        [PerRendererData] _MainTex ("Classroom video", 2D) = "black" {}
        _Glass ("Glass amount", Float) = 0
        _VideoAspect ("Video aspect", Float) = 1.77778
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Glass, _VideoAspect;
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Fragment { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float4 screen : TEXCOORD1; };
            Fragment Vert(Vertex input)
            {
                Fragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.screen = ComputeScreenPos(output.position);
                output.uv = input.uv;
                return output;
            }
            fixed4 Frag(Fragment input) : SV_Target
            {
                float2 screenUv = input.screen.xy / input.screen.w;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 cover = min(float2(aspect / _VideoAspect, _VideoAspect / aspect), 1.0);
                float2 uv = saturate((screenUv - .5) * cover + .5);
                if (_Glass < .5) return float4(tex2D(_MainTex, uv).rgb, 1);
                float2 radius = abs(_MainTex_TexelSize.xy) * 5.5;
                float3 blur = tex2D(_MainTex, uv).rgb * 4.0;
                float weights = 4.0;
                [unroll] for (int y = -2; y <= 2; y++)
                {
                    [unroll] for (int x = -2; x <= 2; x++)
                    {
                        if (x == 0 && y == 0) continue;
                        float weight = 3.0 - .5 * (abs(x) + abs(y));
                        blur += tex2D(_MainTex, saturate(uv + float2(x, y) * radius)).rgb * weight;
                        weights += weight;
                    }
                }
                float2 shape = abs(input.uv - .5) - float2(.482, .47);
                float edge = length(max(shape, 0)) + min(max(shape.x, shape.y), 0) - .016;
                float alpha = 1.0 - smoothstep(-.002, .001, edge);
                float border = smoothstep(-.006, -.002, edge) * .14;
                float3 color = lerp(blur / weights, float3(.014, .017, .022), .60);
                return float4(lerp(color, float3(.54, .58, .63), border), alpha);
            }
            ENDCG
        }
    }
}
