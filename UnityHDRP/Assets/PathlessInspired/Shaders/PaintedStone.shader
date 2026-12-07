Shader "Canyon/PaintedStone"
{
    Properties
    {
        _BaseColor ("Painted albedo", Color) = (0.55,0.55,0.5,1)
        _HazeColor ("Distance haze", Color) = (0.46,0.64,0.72,1)
        _HazeStart ("Haze start", Float) = 65
        _HazeEnd ("Haze end", Float) = 230
    }
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back ZWrite On
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode"="ForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            float4 _BaseColor, _HazeColor;
            float _HazeStart, _HazeEnd;
            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                return o;
            }
            float4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 sun = normalize(float3(-0.55,0.78,-0.32));
                float lit = smoothstep(-0.22, 0.75, dot(n, sun));
                float up = saturate(n.y * 0.5 + 0.5);
                float3 cool = float3(0.40, 0.64, 0.72);
                float3 warm = float3(1.24, 1.04, 0.72);
                float3 paint = _BaseColor.rgb * i.color.rgb;
                float3 shade = paint * lerp(cool, warm, lit) * (0.76 + 0.24 * up);
                float3 view = normalize(GetCameraPositionWS() - i.positionWS);
                float rim = pow(1.0 - saturate(dot(n, view)), 3.0) * lit * 0.12;
                shade += rim * float3(1.0,0.76,0.40);
                float haze = saturate((distance(i.positionWS, GetCameraPositionWS()) - _HazeStart) / max(1.0, _HazeEnd - _HazeStart));
                return float4(lerp(shade, _HazeColor.rgb, haze * 0.72), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthForwardOnly"
            Tags { "LightMode"="DepthForwardOnly" }
            ColorMask 0 ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings Vert(Attributes v) { Varyings o; o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS)); return o; }
            float4 Frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback Off
}
