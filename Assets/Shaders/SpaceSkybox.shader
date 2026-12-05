Shader "SpaceCorridor/SpaceSkybox"
{
    Properties
    {
        [Header(HDRI Cubemap)]
        _Tex                    ("HDRI Cubemap", Cube)                  = "_SkyboxHDR" {}
        _Exposure               ("HDRI Exposure", Range(0, 8))          = 1.0
        _SkyTint                ("Sky Tint", Color)                     = (1, 1, 1, 1)

        [Header(Orientation and Rotation)]
        _Rotation               ("Base Rotation (Deg)", Range(0, 360))  = 0.0
        _OrientationSpeed       ("Orientation Speed (Deg/s)", Range(-60, 60)) = 1.2
        _OrientationAxis        ("Orientation Axis", Vector)            = (0, 1, 0, 0)

        [Header(Procedural Distortion)]
        _DistortionIntensity    ("Distortion Intensity", Range(0, 0.5)) = 0.06
        _DistortionSpeed        ("Distortion Speed", Range(0, 2))       = 0.35
        _DistortionScale        ("Distortion Scale", Range(0.5, 8))     = 2.5

        [Header(Fallback 2D Panorama)]
        _MainTex                ("Fallback Panorama (2D)", 2D)          = "black" {}
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirOS      : TEXCOORD0;
            };

            TEXTURECUBE(_Tex);
            SAMPLER(sampler_Tex);

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _SkyTint;
                float4 _OrientationAxis;
                float  _Exposure;
                float  _Rotation;
                float  _OrientationSpeed;
                float  _DistortionIntensity;
                float  _DistortionSpeed;
                float  _DistortionScale;
            CBUFFER_END

            // ── Funções de Ruído Procedural 3D ───────────────────────────
            float hash3D(float3 p)
            {
                p = frac(p * float3(443.8975, 397.2973, 491.1871));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            float noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);

                float n000 = hash3D(i + float3(0,0,0));
                float n100 = hash3D(i + float3(1,0,0));
                float n010 = hash3D(i + float3(0,1,0));
                float n110 = hash3D(i + float3(1,1,0));
                float n001 = hash3D(i + float3(0,0,1));
                float n101 = hash3D(i + float3(1,0,1));
                float n011 = hash3D(i + float3(0,1,1));
                float n111 = hash3D(i + float3(1,1,1));

                float x00 = lerp(n000, n100, u.x);
                float x10 = lerp(n010, n110, u.x);
                float x01 = lerp(n001, n101, u.x);
                float x11 = lerp(n011, n111, u.x);

                float y0 = lerp(x00, x10, u.y);
                float y1 = lerp(x01, x11, u.y);

                return lerp(y0, y1, u.z) * 2.0 - 1.0;
            }

            float fbm3D(float3 p)
            {
                float val  = noise3D(p) * 0.7;
                val += noise3D(p * 2.03 + float3(2.3, 4.1, 1.7)) * 0.3;
                return val;
            }

            float3 computeFlow(float3 p, float t)
            {
                float3 pt = p + float3(0.08, 0.04, 0.06) * t;
                float fx = fbm3D(pt);
                float fy = fbm3D(pt + float3(17.1, 31.4, 43.7));
                float fz = fbm3D(pt + float3(53.2, 71.9, 11.3));
                return float3(fx, fy, fz);
            }

            float3 rotateAroundAxis(float3 v, float3 axis, float angleRad)
            {
                float s, c;
                sincos(angleRad, s, c);
                return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1.0 - c);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirOS      = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirOS);

                // 1. Orientação / Rotação contínua (Orientation Speed + Base Rotation)
                float3 axis = _OrientationAxis.xyz;
                if (dot(axis, axis) < 0.001)
                    axis = float3(0.0, 1.0, 0.0);
                else
                    axis = normalize(axis);

                float totalAngleDeg = _Rotation + _OrientationSpeed * _Time.y;
                float totalAngleRad = totalAngleDeg * (3.14159265 / 180.0);
                float3 rotatedDir = rotateAroundAxis(dir, axis, totalAngleRad);

                // 2. Distorção Procedural Tangencial
                float3 finalDir = rotatedDir;
                if (_DistortionIntensity > 0.0001)
                {
                    float3 flow = computeFlow(rotatedDir * _DistortionScale, _Time.y * _DistortionSpeed);
                    // Projeta tangencialmente para evitar distorção radial ou singularidades nos polos
                    flow -= rotatedDir * dot(rotatedDir, flow);
                    finalDir = normalize(rotatedDir + flow * _DistortionIntensity);
                }

                // 3. Amostragem do Cubemap HDRI
                half4 skyCol = SAMPLE_TEXTURECUBE(_Tex, sampler_Tex, finalDir);

                // Fallback para 2D se o Cubemap não estiver associado
                if (dot(skyCol.rgb, skyCol.rgb) < 0.00001)
                {
                    float2 panoUV = float2(atan2(finalDir.z, finalDir.x) / 6.2831853 + 0.5,
                                           asin(clamp(finalDir.y, -1.0, 1.0)) / 3.14159265 + 0.5);
                    skyCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, panoUV);
                }

                // 4. Exposição e Tom
                half3 col = skyCol.rgb * _Exposure * _SkyTint.rgb;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
