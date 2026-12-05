Shader "SpaceCorridor/NeonRing"
{
    Properties
    {
        _Color        ("Neon Color",     Color) = (1.0, 0.25, 0.65, 1)
        _EmissionMult ("Emission Mult",  Range(1, 8)) = 3.5
        _PulseSpeed   ("Pulse Speed",    Range(0, 5)) = 2.0
        _FresnelPow   ("Fresnel Power",  Range(0.5, 8)) = 2.0
    }
    SubShader
    {
        // Opaque + ZWrite On para que esferas e anéis NUNCA sumam contra o espaço escuro
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        ZWrite On
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldNormal: TEXCOORD0;
                float3 viewDir    : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float  _EmissionMult;
                float  _PulseSpeed;
                float  _FresnelPow;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS  = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                float3 worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.viewDir     = normalize(GetCameraPositionWS() - worldPos);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float ndotv   = saturate(dot(normalize(IN.worldNormal), normalize(IN.viewDir)));
                float fresnel = pow(1.0 - ndotv, _FresnelPow);
                float pulse   = 0.85 + 0.15 * sin(_Time.y * _PulseSpeed);
                // Núcleo sólido + borda Fresnel ultra-brilhante — fácil de enxergar vindo de longe!
                float3 core     = _Color.rgb * 1.15;
                float3 rim      = _Color.rgb * _EmissionMult * fresnel * 1.5;
                float3 emission = (core + rim) * pulse;
                return half4(emission, 1.0);
            }
            ENDHLSL
        }
    }
}
