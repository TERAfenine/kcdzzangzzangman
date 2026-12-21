Shader "ForestCleanup/PickupGlow" {
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            Blend One One
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL) {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target {
                float3 toEye = GetWorldSpaceViewDir(input.positionWS);
                half rim = 1.0h - saturate(dot(normalize(input.normalWS), normalize(toEye)));
                half fade = 1.0h - smoothstep(8.0, 15.0, length(toEye));
                half glow = (0.046h + 0.31h * rim * rim) * fade;
                return half4(half3(1.0h, 0.76h, 0.40h) * glow, 0.0h);
            }
            ENDHLSL
        }
    }
}
