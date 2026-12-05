Shader "SpaceCorridor/GridCube"
{
    Properties
    {
        _BaseColor    ("Base Color",     Color) = (0.01, 0.02, 0.06, 1)
        _GridColor    ("Grid Color",     Color) = (1.0, 0.88, 0.05, 1)
        _GridThickness("Grid Thickness", Range(0.01, 0.1)) = 0.045
        _GridScale    ("Grid Scale",     Range(1, 20))     = 5.0
        _EmissionStrength("Emission Strength", Range(0, 5)) = 2.5
        _PulseSpeed   ("Pulse Speed",    Range(0, 5))      = 1.8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 worldPos   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _GridColor;
                float  _GridThickness;
                float  _GridScale;
                float  _EmissionStrength;
                float  _PulseSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv         = IN.uv * _GridScale;
                OUT.worldPos   = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.fogFactor  = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            float GridLine(float2 uv, float thickness)
            {
                float2 f = abs(frac(uv) - 0.5);
                float2 df = fwidth(uv) * 1.5;
                float2 g = smoothstep(df, df + thickness, f);
                return 1.0 - min(g.x, g.y);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float grid = GridLine(IN.uv, _GridThickness);
                float pulse = 0.7 + 0.3 * sin(_Time.y * _PulseSpeed);
                float4 emission = _GridColor * grid * _EmissionStrength * pulse;
                float4 col = lerp(_BaseColor, _GridColor, grid * 0.3) + emission;
                col.a = 1.0;
                col.rgb = MixFog(col.rgb, IN.fogFactor);
                return col;
            }
            ENDHLSL
        }

        // Shadow pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}
