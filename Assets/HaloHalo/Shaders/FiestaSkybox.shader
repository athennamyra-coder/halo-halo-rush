Shader "HaloHalo/FiestaSkybox"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.32, 0.58, 0.95, 1)
        _HorizonColor ("Horizon Color", Color) = (1.0, 0.86, 0.7, 1)
        _BottomColor ("Bottom Color", Color) = (0.55, 0.62, 0.55, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.92, 0.75, 1)
        _SunDirection ("Sun Direction", Vector) = (0.3, 0.5, 0.6, 0)
        _SunSize ("Sun Size", Range(0.001, 0.2)) = 0.04
        _HorizonSharpness ("Horizon Sharpness", Range(0.5, 8)) = 2.4
        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _CloudShade ("Cloud Shade", Color) = (0.85, 0.82, 0.92, 1)
        _CloudCover ("Cloud Cover", Range(0, 1)) = 0.45
        _CloudScale ("Cloud Scale", Float) = 1.6
        _CloudSpeed ("Cloud Speed", Float) = 0.006
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half4 _SunColor;
                float4 _SunDirection;
                float _SunSize;
                float _HorizonSharpness;
                half4 _CloudColor;
                half4 _CloudShade;
                float _CloudCover;
                float _CloudScale;
                float _CloudSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float value = 0.0;
                float amplitude = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    value += noise(p) * amplitude;
                    p = p * 2.03 + float2(1.7, 9.2);
                    amplitude *= 0.5;
                }
                return value;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.direction);
                float up = dir.y;
                float topBlend = pow(saturate(up), 1.0 / _HorizonSharpness);
                float bottomBlend = pow(saturate(-up), 0.6);
                half3 color = lerp(_HorizonColor.rgb, _TopColor.rgb, topBlend);
                color = lerp(color, _BottomColor.rgb, bottomBlend);

                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(dir, sunDir));
                float disc = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.6, sunDot);
                float glow = pow(sunDot, 24.0) * 0.45 + pow(sunDot, 4.0) * 0.12;
                color += _SunColor.rgb * (disc * 1.6 + glow);

                if (up > 0.0)
                {
                    float2 uv = dir.xz / (up + 0.18) * _CloudScale;
                    uv += _Time.y * _CloudSpeed * float2(1.0, 0.4);
                    float density = fbm(uv);
                    float shape = smoothstep(1.0 - _CloudCover, 1.0 - _CloudCover + 0.22, density);
                    float shade = fbm(uv * 1.8 + 3.1);
                    half3 cloud = lerp(_CloudShade.rgb, _CloudColor.rgb, saturate(shade * 1.3 + sunDot * 0.4));
                    float fade = smoothstep(0.0, 0.25, up);
                    color = lerp(color, cloud, shape * fade * 0.92);
                }
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
