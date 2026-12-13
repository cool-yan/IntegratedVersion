// 外轮廓（反向外壳法）+ 闪烁：给物体加第二个材质使用，描边宽度固定为屏幕像素
Shader "Custom/SnailOutline_URP"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (1, 0.9, 0.2, 1)
        _OutlineWidth ("Outline Width (pixels)", Float) = 3
        _BlinkSpeed   ("Blink Speed (0 = no blink)", Float) = 4
        _BlinkMin     ("Blink Min Strength", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" }

        Pass
        {
            Name "Outline"
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _BlinkSpeed;
                float _BlinkMin;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float pulse       : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                // 0~1 的脉冲值，_BlinkSpeed 为 0 时恒为 1（不闪烁）
                float wave = 0.5 + 0.5 * sin(_Time.y * _BlinkSpeed);
                float pulse = (_BlinkSpeed > 0.0) ? lerp(_BlinkMin, 1.0, wave) : 1.0;

                float4 posCS = TransformObjectToHClip(IN.positionOS.xyz);

                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                float2 dir = mul(UNITY_MATRIX_VP, float4(normalWS, 0)).xy;
                dir = dir / max(length(dir), 1e-4);

                // 宽度跟着脉冲变化
                float2 offset = dir * (_OutlineWidth * pulse) * 2.0 / _ScreenParams.xy;
                posCS.xy += offset * posCS.w;

                OUT.positionCS = posCS;
                OUT.pulse = pulse;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // 亮度也跟着脉冲变化
                return half4(_OutlineColor.rgb * IN.pulse, _OutlineColor.a);
            }
            ENDHLSL
        }
    }
}
