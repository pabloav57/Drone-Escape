Shader "Drone Escape/Flight Ground"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Detalle del terreno", 2D) = "gray" {}
        _Park ("Hierba", Color) = (0.34, 0.56, 0.40, 1)
        _Road ("Asfalto", Color) = (0.27, 0.30, 0.36, 1)
        _Sand ("Arena", Color) = (0.85, 0.60, 0.36, 1)
        _Night ("Pista nocturna", Color) = (0.14, 0.18, 0.29, 1)
        [HideInInspector] _Biomes ("Mezcla de superficies", Vector) = (1,0,0,0)
        [HideInInspector] _MarkerIntensity ("Intensidad de las balizas", Range(0,1)) = 1
        [HideInInspector] _Landscape ("Campo y montaña", Vector) = (0,0,0,0)
        [HideInInspector] _Travel ("Avance de la ciudad", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Park, _Road, _Sand, _Night;
                half4 _Biomes;
                half4 _Landscape;
                float _Travel;
                half _MarkerIntensity;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.world);
                return output;
            }

            // Distancia a la marca repetida más próxima, también para coordenadas negativas.
            float RepeatDistance(float v, float period)
            {
                return abs(frac(v / period + 0.5) - 0.5) * period;
            }

            // Cobertura del píxel para que las líneas finas se desvanezcan en la distancia.
            half Stripe(float distance, float radius, float pixel)
            {
                return saturate((radius - distance) / pixel + 0.5) * saturate(2 * radius / pixel);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // El plano sigue al dron, pero las marcas permanecen ancladas a la ciudad.
                float2 p = input.world.xz + float2(0, _Travel);
                float2 pixel = max(fwidth(p), 0.002);
                float x = abs(p.x);
                float z = p.y;
                float d8 = RepeatDistance(z, 8);
                half park = _Biomes.x, road = _Biomes.y, sand = _Biomes.z, night = _Biomes.w;
                half paved = road + night;
                half3 noise = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * float2(0.021, 0.016)).rgb - 0.5;
                half3 grain = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * 0.31).rgb - 0.5;

                // Césped segado por franjas, rodadas en la calzada y ondulaciones en la arena.
                half mowing = smoothstep(3.88, 4.12, RepeatDistance(z, 16)) - 0.5;
                half tracks = 1 - smoothstep(0.12, 0.60, abs(abs(x - 2.85) - 0.92));
                half ripple = sin(z * 2.6 + p.x * 1.2 + noise.r * 10) * saturate(1 - pixel.y * 1.6);
                half3 surface = _Park.rgb * park * (1 + 0.19 * mowing)
                              + (_Road.rgb * road + _Night.rgb * night) * (1 - 0.19 * tracks)
                              + _Sand.rgb * sand * (1 + 0.14 * ripple);
                surface *= 1 + (0.26 + 0.53 * (park + sand)) * noise.g + 0.32 * grain.r;
                surface += park * half3(0.10, 0.055, 0.004) * noise.b;

                // Losas y juntas de las aceras, con un arcén a cada lado del corredor.
                float slabX = RepeatDistance(x - 7.5, 3);
                float slabZ = RepeatDistance(z, 4);
                half seams = max(Stripe(slabX, 0.023, pixel.x), Stripe(slabZ, 0.023, pixel.y));
                half3 concrete = lerp(half3(0.24, 0.275, 0.29), half3(0.055, 0.074, 0.115), night);
                concrete *= 1 - 0.55 * seams + 0.25 * noise.r + 0.28 * grain.g;
                half3 verge = surface * 0.76;
                half curb = Stripe(abs(x - 10.5), 0.105, pixel.x) + Stripe(abs(x - 16), 0.105, pixel.x);
                half serviceLine = Stripe(abs(x - 13.25), 0.065, pixel.x) * Stripe(d8, 1.25, pixel.y);
                verge = lerp(verge, half3(0.35, 0.38, 0.42), paved * serviceLine);
                // Arena acumulada sobre el límite de la acera.
                float drift = sand * (1.3 + noise.b * 6 + noise.g * 3);
                half sidewalk = max(Stripe(abs(x - 9), 1.5, pixel.x), smoothstep(16, 16.3, x - drift));
                half3 color = lerp(surface, lerp(verge, concrete, sidewalk), 1 - Stripe(x, 6.5, pixel.x));

                color *= 1 - 0.38 * curb * (1 - sand);

                // El paisaje de la etapa rodea la pista, que mantiene su ciclo por puntos.
                half outside = smoothstep(7.5, 11.0, x + noise.r);
                half rows = smoothstep(3.9, 4.1, RepeatDistance(x + 0.35 * z, 16));
                half3 field = lerp(half3(0.13, 0.32, 0.075), half3(0.27, 0.43, 0.10), rows);
                half3 rock = lerp(half3(0.16, 0.20, 0.24), half3(0.41, 0.48, 0.53), smoothstep(-0.2, 0.25, noise.g));
                half3 terrain = field * _Landscape.x + rock * _Landscape.y;
                terrain *= 1 + 0.45 * noise.b + 0.5 * grain.g;
                color = color * (1 - outside * (_Landscape.x + _Landscape.y)) + terrain * outside;

                // Guías laterales, balizas encastradas y franjas diagonales en los bordes.
                half3 paint = lerp(half3(0.84, 0.85, 0.72), half3(0.035, 0.46, 0.61), night);
                half3 gold = lerp(half3(0.98, 0.55, 0.11), half3(0.11, 0.76, 1), night);
                half rail = Stripe(abs(x - 6.8), 0.68, pixel.x);
                color = lerp(color, half3(0.055, 0.076, 0.094) * (1 - 0.65 * seams), rail);
                half hatch = Stripe(RepeatDistance(z + x, 2.0), 0.41, pixel.y + pixel.x)
                           * Stripe(abs(x - 7.19), 0.22, pixel.x);
                color = lerp(color, gold, hatch * 0.65 * _MarkerIntensity);
                half border = Stripe(abs(x - 5.94), 0.065, pixel.x);
                half ticks = Stripe(abs(x - 5.45), 0.30, pixel.x) * Stripe(d8, 0.14, pixel.y);
                color = lerp(color, paint, max(border, ticks) * 0.83);
                half beacon = Stripe(abs(x - 6.52), 0.105, pixel.x) * Stripe(d8, 0.66, pixel.y);
                half glow = saturate(1 - abs(x - 6.52) * 1.45) * saturate(1 - d8 * 0.76);

                // Doble flecha sobre la pista y líneas discontinuas en la carretera.
                float arrow = RepeatDistance(z + x * 0.57 - 4, 24);
                half chevrons = Stripe(abs(arrow - 0.60), 0.19, pixel.y + pixel.x * 0.57)
                              * Stripe(x, 1.75, pixel.x);
                half dash = Stripe(x, 0.10, pixel.x) * Stripe(d8, 1.75, pixel.y);
                half marks = lerp(chevrons * 0.55, dash, road);
                color = lerp(color, lerp(paint, gold, road), marks);
                half edge = Stripe(abs(x - 6.95), 0.038, pixel.x);
                color = lerp(color, gold, edge);

                float4 shadow = TransformWorldToShadowCoord(input.world, false);
                Light sun = GetMainLight(shadow, input.world, half4(1,1,1,1), true, false);
                half3 ambient = 0.23 + unity_AmbientSky.rgb * 0.48;
                half3 light = ambient + sun.color * saturate(sun.direction.y) * sun.shadowAttenuation;
                color *= light;
                color += gold * _MarkerIntensity * (beacon * 1.4 + glow * glow * 0.52);
                color += night * _MarkerIntensity * paint * (border + marks + edge) * 0.64;
                return half4(BlendDistanceFog(color, input.positionCS), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
