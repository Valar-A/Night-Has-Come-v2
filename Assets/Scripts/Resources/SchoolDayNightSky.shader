Shader "Blackwood/School Day Night Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.12, 0.39, 0.78, 1)
        _Horizon ("Horizon", Color) = (0.62, 0.83, 0.98, 1)
        _SunDirection ("Sun direction", Vector) = (0, 1, 0, 0)
        _MoonDirection ("Moon direction", Vector) = (0, -1, 0, 0)
        _Night ("Night", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _Zenith, _Horizon;
            float4 _SunDirection, _MoonDirection;
            float _Night;

            struct Attributes
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = input.vertex.xyz;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float elevation = saturate(direction.y);
                float3 sky = lerp(_Horizon.rgb, _Zenith.rgb, sqrt(elevation));
                sky *= lerp(0.48, 1.0, smoothstep(-0.36, 0.04, direction.y));

                float sunFacing = saturate(dot(direction, _SunDirection.xyz));
                float moonFacing = saturate(dot(direction, _MoonDirection.xyz));
                float sunVisible = smoothstep(-0.065, 0.035, _SunDirection.y) * (1.0 - _Night);
                float moonBrightness = lerp(0.12, 1.0, _Night);
                float sunDisc = smoothstep(0.99952, 0.99966, sunFacing);
                float moonDisc = smoothstep(0.99935, 0.99952, moonFacing);

                sky += sunVisible * (sunDisc * float3(2.5, 1.75, 0.95)
                    + pow(sunFacing, 38.0) * float3(0.42, 0.18, 0.05));
                sky += moonBrightness * (moonDisc * float3(0.9, 1.05, 1.35)
                    + pow(moonFacing, 96.0) * float3(0.045, 0.075, 0.16));
                return float4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
