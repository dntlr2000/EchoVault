Shader "EchoVault/EscapeRoute"
{
    Properties
    {
        _Color ("Route color", Color) = (0.2, 0.95, 1, 0.9)
        _WidthScale ("Line width", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _ZTest;
                float _WidthScale;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            // 경로의 미터 단위 UV를 화면까지 그대로 전달합니다.
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            // 출구 방향으로 움직이는 점선 화살표를 텍스처 없이 그립니다.
            half4 Frag(Varyings input) : SV_Target
            {
                float phase = frac((input.uv.x - _Time.y * 1.8) / 2.4);
                float width = phase < 0.4 ? 0.4 : (0.72 - phase) / 0.32;
                clip(0.72 - phase);
                clip(width * _WidthScale - abs(input.uv.y));
                return _Color;
            }
            ENDHLSL
        }
    }
}
