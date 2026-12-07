Shader "Canyon/EmberRibbon"
{
    Properties { _Tint ("Emissive tint", Color) = (3, 0.45, 0.06, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode"="ForwardOnly" }
            Blend SrcAlpha One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            float4 _Tint;
            struct Attributes { float3 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS)); o.color=v.color; o.uv=v.uv; return o; }
            float4 Frag(Varyings i) : SV_Target
            {
                float soft = saturate(1.0 - abs(i.uv.y * 2.0 - 1.0));
                return float4(_Tint.rgb * i.color.rgb, _Tint.a * i.color.a * soft);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
