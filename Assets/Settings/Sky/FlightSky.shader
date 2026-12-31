Shader "Drone Escape/Flight Sky"
{
    Properties
    {
        [NoScaleOffset] _CloudNoise ("Ruido de nubes", 2D) = "gray" {}
        _CycleSeconds ("Ciclo en segundos (0 = manual)", Range(0, 240)) = 80
        _Storm ("Tormenta (vista previa o manual)", Range(0, 1)) = 0
        _WindSpeed ("Velocidad del viento", Range(0, 3)) = 1
        _Lightning ("Resplandor en las nubes", Range(0, 1)) = 0.6
        [HideInInspector] _SkyTime ("Tiempo", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CloudNoise);
            SAMPLER(sampler_CloudNoise);
            CBUFFER_START(UnityPerMaterial)
                float _SkyTime, _Storm, _WindSpeed, _Lightning, _CycleSeconds;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ray : TEXCOORD0;
                float4 lightning : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.ray = positionOS;
                float period = (_SkyTime + 1.0) / 9.5;
                float pulse = 1.0 - smoothstep(0.0, 0.085, abs(frac(period) - 0.5));
                output.lightning.xyz = normalize(float3(0.48 * sin(floor(period) * 2.4), 0.3, 1));
                output.lightning.w = pulse * smoothstep(0.68, 1.0, _Storm) * _Lightning;
                return output;
            }

            // Ruido periódico precalculado: masas de nubes, detalle y cobertura de gran escala.
            half3 Noise(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_CloudNoise, sampler_CloudNoise, uv).rgb;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.ray);
                float height = saturate(ray.y);
                float storm = _Storm;
                float dusk = 4.0 * storm * (1.0 - storm);
                float2 wind = _SkyTime * _WindSpeed * float2(-0.0045, 0.0016);

                // Paleta en espacio perceptual. El horizonte se funde con la niebla de la ciudad.
                half3 horizon = lerp(half3(1.0, 0.68, 0.46), half3(0.52, 0.63, 0.74), storm);
                half3 middle = lerp(half3(1.0, 0.40, 0.35), half3(0.30, 0.42, 0.59), storm);
                half3 zenith = lerp(half3(0.105, 0.19, 0.44), half3(0.055, 0.10, 0.21), storm);
                half3 sky = lerp(horizon, middle, smoothstep(0.01, 0.24, height));
                sky = lerp(sky, zenith, smoothstep(0.17, 0.55, height));
                sky += half3(0.04, -0.035, 0.11) * dusk;

                float3 sun = normalize(float3(-0.125, 0.30, 1.0));
                float distanceToSun = length(ray - sun);
                float glow = exp2(-4.3 * distanceToSun) * (1.0 - storm);
                sky += half3(0.32, 0.4, 0.015) * glow;
                sky += half3(0.30, 0.21, 0.13) * exp2(-17.0 * distanceToSun) * (1.0 - storm);
                float disk = 1.0 - smoothstep(0.040, 0.044, distanceToSun);
                sky = lerp(sky, half3(1.6, 1.32, 0.89), disk * (1.0 - smoothstep(0.15, 0.65, storm)));

                // Proyección sobre dos capas horizontales. La inferior se desplaza más deprisa.
                float2 plane = ray.xz / (height + 0.095);
                half3 high = Noise(plane * float2(0.078, 0.17) + wind * 0.52);
                float streaks = smoothstep(0.43, 0.78, high.r * 0.8 + high.g * 0.2);
                sky = lerp(sky, lerp(half3(1.0,0.77,0.63), half3(0.62,0.71,0.81), storm),
                    streaks * smoothstep(0.02, 0.20, height) * 0.55);

                float2 uv = plane * 0.145 + wind + float2(0.245, 0.169);
                half3 detail = Noise(uv * 1.84 - wind * 0.45);
                uv += (detail.rb - 0.5) * 0.042;
                half3 mass = Noise(uv);
                half3 litSide = Noise(uv + float2(-0.009, 0.016));
                float density = mass.r * 0.70 + mass.b * 0.20 + detail.g * 0.10;
                density += 0.06 + storm * 0.142 - glow * 0.105;
                float cover = smoothstep(0.48, 0.555, density) * smoothstep(0.035, 0.165, height);
                float depth = smoothstep(0.47, 0.78, density);
                float light = saturate(0.36 + 2.4 * (mass.r - litSide.r) - depth * 0.52);
                half3 shade = lerp(half3(0.27,0.19,0.37), half3(0.055,0.095,0.18), storm);
                half3 edge = lerp(half3(1.0,0.54,0.39), half3(0.44,0.54,0.68), storm);
                half3 cloud = lerp(shade, edge, light);
                cloud += half3(0.85,0.52,0.23) * glow * (1.0 - depth);
                cloud += half3(0.16,0.11,0.09) * (1.0 - depth) * (1.0 - storm);
                sky = lerp(sky, cloud, cover);

                // Iluminación difusa de tormenta, confinada a las nubes lejanas.
                float3 delta = ray - input.lightning.xyz;
                sky += half3(0.48,0.55,0.84) * exp2(-18.0 * dot(delta,delta)) * cover * input.lightning.w;

                half3 color = sky * sky;
                return half4(lerp(unity_FogColor.rgb, color, smoothstep(0.0,0.085,height)), 1.0);
            }
            ENDHLSL
        }
    }
}