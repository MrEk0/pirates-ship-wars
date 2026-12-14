Shader "Pirates Ship Wars/Sea"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI", 2D) = "white" {}
        _Waves ("Seamless waves", 2D) = "gray" {}
        _SeaTime ("Match time", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _Waves;
            float _SeaTime;

            Varyings Vert(Vertex input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.position);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                // Grid and tactical overlays use zero UV. Water UVs are measured in cells.
                if (input.uv.x < -0.5)
                {
                    float angle = input.uv.y;
                    half drift = sin(5 * angle + _SeaTime) * 0.09h;
                    half wave = frac(-input.uv.x - 0.34 * _SeaTime + drift);
                    half edge = smoothstep(0.0h, 0.18h, wave) * (1 - smoothstep(0.18h, 0.72h, wave));
                    half crest = 0.5h + 0.5h * sin(8 * angle - _SeaTime * 1.65);
                    half alpha = (2 + input.uv.x) * (0.22h + edge * (0.32h + crest));
                    return fixed4(input.color.rgb, input.color.a * saturate(alpha));
                }

                if (input.uv.x < 0.5)
                {
                    return input.color;
                }

                float2 coord = float2(input.uv.x + input.uv.y * 0.18, input.uv.y - input.uv.x * 0.09);
                coord *= float2(0.125, 0.26);
                half a = tex2D(_Waves, coord + float2(0.009, -0.013) * _SeaTime).r;
                half b = tex2D(_Waves, coord * float2(1.7, 2.4) + float2(-0.02, 0.016) * _SeaTime + 0.29).r;
                half swell = a * 0.64h + b * 0.36h;
                half ripple = 1 - smoothstep(0.003h, 0.028h, abs(swell - 0.57h));
                half glint = smoothstep(0.57h, 0.75h, a) * smoothstep(0.48h, 0.72h, b);
                half3 water = input.color.rgb * (0.74h + 0.54h * swell);
                water += half3(0.48h, 0.93h, 0.96h) * (ripple * 0.024h + glint * 0.17h);
                return fixed4(water, 1);
            }
            ENDCG
        }
    }
}
