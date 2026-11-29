// Shader de personajes de GTP QroCITY stories (URP 17, Forward+).
// Identidad visual del GDD §4.7: "texturas tipo cómic y contornos gruesos que separan al jugador, los NPC y el entorno".
// - Pasada principal: sombreado en dos bandas (cel shading) con la luz principal, sus sombras y las luces
//   adicionales (postes, foco del helicóptero) también en bandas. _MinBrightness evita que de noche los
//   personajes se pierdan en la oscuridad.
// - Pasada de contorno (LightMode SRPDefaultUnlit, que URP dibuja además de la principal): casco invertido.
//   Los vértices se empujan desde el centro del objeto, en metros de mundo; así el contorno no se abre en las
//   esquinas de los cubos (los vértices duplicados de una esquina comparten posición y, por lo tanto, dirección).
// - ShadowCaster y DepthOnly estándar de URP.
Shader "GTP/Toon"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _ShadeStrength ("Fuerza de la sombra", Range(0, 1)) = 0.45
        _ShadeThreshold ("Umbral de la sombra", Range(-1, 1)) = 0.05
        _MinBrightness ("Brillo mínimo", Range(0, 1)) = 0.32
        _RimStrength ("Borde de luz", Range(0, 1)) = 0.18
        _OutlineColor ("Color del contorno", Color) = (0.07, 0.05, 0.1, 1)
        _OutlineWidth ("Grosor del contorno (m)", Range(0, 0.1)) = 0.03
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _ShadeStrength;
            half _ShadeThreshold;
            half _MinBrightness;
            half _RimStrength;
            half4 _OutlineColor;
            float _OutlineWidth;
            float4 _BaseMap_ST;
            half _Cutoff;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        ENDHLSL

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            // 0 en la parte en sombra, 1 en la iluminada, con un borde corto (aspecto de cómic).
            half Band(half nDotL)
            {
                return smoothstep(_ShadeThreshold, _ShadeThreshold + 0.06h, nDotL);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 normalWS = normalize(input.normalWS);
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);

                half3 ambient = SampleSH(normalWS);

                Light mainLight = GetMainLight(inputData.shadowCoord);
                half mainBand = Band(dot(normalWS, mainLight.direction)) * step(0.5h, mainLight.shadowAttenuation);
                half3 lighting = mainLight.color * lerp(1.0h - _ShadeStrength, 1.0h, mainBand);

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                    half attenuation = light.distanceAttenuation * light.shadowAttenuation;
                    half band = lerp(1.0h - _ShadeStrength, 1.0h, Band(dot(normalWS, light.direction)));
                    // Atenuación también escalonada: el círculo de luz de un poste se lee como una mancha plana.
                    half steps = ceil(saturate(attenuation) * 3.0h) / 3.0h;
                    lighting += light.color * band * steps;
                LIGHT_LOOP_END
                #endif

                half3 light = max(lighting + ambient, _MinBrightness.xxx);
                half rim = pow(1.0h - saturate(dot(normalWS, viewWS)), 4.0h) * _RimStrength;
                half3 color = _BaseColor.rgb * light + rim * _BaseColor.rgb;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fogFactor : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 fromCenterOS = input.positionOS.xyz;
                float3 directionWS = TransformObjectToWorldDir(dot(fromCenterOS, fromCenterOS) > 1e-6 ? fromCenterOS : float3(0, 1, 0));
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz) + normalize(directionWS) * _OutlineWidth;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
