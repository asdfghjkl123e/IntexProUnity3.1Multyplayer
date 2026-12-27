Shader "UI/Blueprint Colorize"
{
    Properties
    {
        [PerRendererData] _MainTex ("Source", 2D) = "white" {}
        _PaperDark ("Paper Dark", Color) = (0.01, 0.16, 0.72, 1)
        _PaperMid ("Paper Mid", Color) = (0.03, 0.42, 0.95, 1)
        _PaperLight ("Paper Light", Color) = (0.68, 0.95, 1, 1)
        _PaperNoise ("Paper Texture", Range(0, 1)) = 0.18
        _LineStrength ("Line Strength", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Blueprint Colorize"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            float4 _PaperDark;
            float4 _PaperMid;
            float4 _PaperLight;
            float _PaperNoise;
            float _LineStrength;

            struct AppData
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(AppData input)
            {
                Varyings output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
                output.color = input.color;
                return output;
            }

            float Luminance(float3 color)
            {
                return dot(color, float3(0.2126, 0.7152, 0.0722));
            }

            float Hash21(float2 position)
            {
                position = frac(position * float2(123.34, 456.21));
                position += dot(position, position + 45.32);
                return frac(position.x * position.y);
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float3 source = tex2D(_MainTex, input.uv).rgb;
                float sourceLuminance = Luminance(source);

                // Lift the source into a readable range before applying the paper ramp.
                // Dark geometry remains royal blue; lit surfaces become cyan/white.
                float paperValue = saturate((sourceLuminance - 0.025) * 1.65 + 0.08);
                paperValue = pow(paperValue, 0.82);

                float3 blueprint = lerp(_PaperDark.rgb, _PaperMid.rgb, smoothstep(0.05, 0.52, paperValue));
                blueprint = lerp(blueprint, _PaperLight.rgb, smoothstep(0.48, 0.96, paperValue));

                // Turn strong local changes in the rendered scene into pale technical ink.
                float left = Luminance(tex2D(_MainTex, input.uv - float2(_MainTex_TexelSize.x, 0)).rgb);
                float right = Luminance(tex2D(_MainTex, input.uv + float2(_MainTex_TexelSize.x, 0)).rgb);
                float below = Luminance(tex2D(_MainTex, input.uv - float2(0, _MainTex_TexelSize.y)).rgb);
                float above = Luminance(tex2D(_MainTex, input.uv + float2(0, _MainTex_TexelSize.y)).rgb);
                float edge = abs(sourceLuminance - left) + abs(sourceLuminance - right) +
                             abs(sourceLuminance - below) + abs(sourceLuminance - above);
                edge = saturate(edge * 2.1) * _LineStrength;
                blueprint = lerp(blueprint, _PaperLight.rgb, edge);

                // A restrained paper grain keeps the result from looking like a flat filter.
                float fineGrain = Hash21(input.uv / max(_MainTex_TexelSize.xy, float2(0.0001, 0.0001)) * 0.035);
                float broadGrain = Hash21(input.uv * 180.0);
                float grain = (fineGrain - 0.5) * 0.035 + (broadGrain - 0.5) * 0.02;
                blueprint += grain * _PaperNoise;

                return fixed4(saturate(blueprint), 1.0) * input.color;
            }
            ENDHLSL
        }
    }
}
