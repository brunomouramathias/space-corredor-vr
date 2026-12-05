Shader "SpaceCorridor/ShipBody"
{
    Properties
    {
        _MainTex        ("Albedo Texture (Nave)", 2D)        = "white" {}
        _EmissionMap    ("Emission Texture",     2D)        = "black" {}
        _BaseColor      ("Base Color Tint",      Color)     = (1.0, 1.0, 1.0, 1)
        _AccentColor    ("Accent Color",         Color)     = (0.0, 0.8, 1.0, 1)
        _EmissionColor  ("Emission Color",       Color)     = (0.0, 0.8, 1.0, 1)
        _EmissionMult   ("Emission Intensity",   Range(0, 10)) = 2.5
        _PulseSpeed     ("Pulse Speed",          Range(0, 5))  = 1.5
        _MetallicGloss  ("Metallic",             Range(0, 1))  = 0.85
        _SmoothnessVal  ("Smoothness",           Range(0, 1))  = 0.75
        _FresnelPow     ("Fresnel Power",        Range(0.5, 8)) = 2.0
        _FresnelColor   ("Fresnel Color",        Color)     = (0.1, 0.5, 1.0, 1)
        _PanelLines     ("Panel Line Strength",  Range(0, 1))  = 0.25
        _CockpitColor   ("Cockpit Color",        Color)     = (0.1, 0.9, 1.0, 1)
        _DamageFlash    ("Damage Flash",         Range(0, 1))  = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos   : TEXCOORD0;
                float3 worldNorm  : TEXCOORD1;
                float3 viewDir    : TEXCOORD2;
                float2 uv         : TEXCOORD3;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _AccentColor;
                float4 _EmissionColor;
                float  _EmissionMult;
                float  _PulseSpeed;
                float  _MetallicGloss;
                float  _SmoothnessVal;
                float  _FresnelPow;
                float4 _FresnelColor;
                float  _PanelLines;
                float4 _CockpitColor;
                float  _DamageFlash;
            CBUFFER_END

            // Hash para ruído de painel
            float hash2(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // Grid de linhas de painel
            float panelGrid(float2 uv, float scale)
            {
                float2 grid = frac(uv * scale);
                float2 lDist = abs(grid - 0.5);
                float  pLine = 1.0 - smoothstep(0.0, 0.04, min(lDist.x, lDist.y) - 0.46);
                return pLine;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vpi = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = vpi.positionCS;
                OUT.worldPos   = vpi.positionWS;
                OUT.worldNorm  = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDir    = normalize(GetCameraPositionWS() - vpi.positionWS);
                OUT.uv         = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.worldNorm);
                float3 V = normalize(IN.viewDir);

                // ---- Fresnel (brilho de borda) ----
                float  fresnel    = pow(1.0 - saturate(dot(N, V)), _FresnelPow);
                float3 fresnelCol = _FresnelColor.rgb * fresnel;

                // ---- Amostragem das texturas de casco e emissão ----
                float4 hullTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                float4 emitTex = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, IN.uv);

                // ---- Linhas de painel ----
                float panels = panelGrid(IN.uv, 8.0) * _PanelLines;

                // ---- Cor base: textura da nave combinada com tint ----
                float3 baseCol = hullTex.rgb * _BaseColor.rgb;
                baseCol = lerp(baseCol, _AccentColor.rgb, panels * 0.3);

                // ---- Iluminação direcional básica ----
                Light mainLight = GetMainLight();
                float NdotL  = saturate(dot(N, normalize(mainLight.direction)));
                float ambient = 0.20;
                float3 diffuse = baseCol * (mainLight.color * NdotL * (1.0 - _MetallicGloss * 0.5) + ambient);

                // ---- Especular Blinn-Phong ----
                float3 H      = normalize(normalize(mainLight.direction) + V);
                float  spec   = pow(saturate(dot(N, H)), _SmoothnessVal * 128.0) * _MetallicGloss;
                float3 specCol = mainLight.color * spec * lerp(float3(1,1,1), _AccentColor.rgb, 0.4);

                // ---- Emissão: textura neon + propulsores + cockpit ----
                float  pulse    = 0.7 + 0.3 * sin(_Time.y * _PulseSpeed);
                float  thruster = saturate(1.0 - IN.uv.y * 5.0);         // cauda
                float  cockpit  = saturate((IN.uv.y - 0.7) * 8.0);       // nariz/cockpit
                float3 emission = emitTex.rgb * _EmissionColor.rgb * _EmissionMult * (0.8 + 0.3 * pulse)
                                + _EmissionColor.rgb  * _EmissionMult * pulse * thruster
                                + _CockpitColor.rgb   * _EmissionMult * 0.7 * pulse * cockpit;

                // ---- Flash de dano (vermelho piscante) ----
                float3 damageCol = lerp(float3(0,0,0), float3(1.2, 0.1, 0.0),
                                        _DamageFlash * (0.5 + 0.5 * sin(_Time.y * 20.0)));

                // ---- Composição final ----
                float3 col = diffuse + specCol + fresnelCol + emission + damageCol;

                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // Shadow caster pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct AttrS { float4 positionOS : POSITION; };
            struct VarS  { float4 positionCS : SV_POSITION; };

            VarS vertShadow(AttrS IN)
            {
                VarS OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }
            half4 fragShadow(VarS IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
