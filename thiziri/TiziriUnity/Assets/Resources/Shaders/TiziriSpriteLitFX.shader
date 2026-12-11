// Sprite éclairé par les lumières 2D d'URP (base : Sprite-Lit-Default d'URP 17),
// avec deux effets propres à Tiziri :
//  · contour pixel art (1 pixel ou plus), couleur HDR possible : un contour rouge
//    intense donne le « halo » des ennemis grâce au bloom ;
//  · vent : les lignes du haut du sprite (cheveux, foulard, palmes) ondulent par
//    décalages d'un pixel entier, pour rester net.
Shader "Tiziri/URP/SpriteLitFX"
{
    Properties
    {
        _MainTex("Diffuse", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _OutlineSize("Contour (pixels)", Float) = 0
        [HDR] _OutlineColor("Couleur du contour", Color) = (0.1, 0.1, 0.1, 1)
        _WindStrength("Vent (pixels)", Float) = 0
        _WindSpeed("Vitesse du vent", Float) = 2.2
        _WindHeight("Hauteur du sprite (unités)", Float) = 1.5
        _WindTop("Début de la zone qui ondule (0-1)", Float) = 0.55
        _WindDir("Direction du vent (+1 / -1)", Float) = 1
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex LitVertex
            #pragma fragment LitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color        : COLOR;
                float heightOS     : TEXCOORD4;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _OutlineSize;
                half4 _OutlineColor;
                float _WindStrength;
                float _WindSpeed;
                float _WindHeight;
                float _WindTop;
                float _WindDir;
            CBUFFER_END
            float4 _MainTex_TexelSize;

            Varyings LitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                o.heightOS = input.positionOS.y;
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 texel = _MainTex_TexelSize.xy;

                // vent : décalage horizontal d'un nombre entier de pixels, plus fort en haut du sprite
                if (_WindStrength > 0)
                {
                    float h = saturate(input.heightOS / max(_WindHeight, 0.01));
                    float w = smoothstep(_WindTop, 1.0, h);
                    float row = floor(uv.y / max(texel.y, 1e-6));
                    float s = sin(_Time.y * _WindSpeed + row * 0.35) + 0.4 * sin(_Time.y * _WindSpeed * 1.7 + row * 0.9);
                    uv.x += round(s * _WindStrength * w) * texel.x * _WindDir;
                }

                half4 main = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                // contour : pixel transparent touchant un pixel opaque -> couleur du contour (non éclairée)
                if (_OutlineSize > 0 && main.a < 0.5)
                {
                    float2 o = texel * _OutlineSize;
                    half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(o.x, 0)).a;
                    a = max(a, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(o.x, 0)).a);
                    a = max(a, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0, o.y)).a);
                    a = max(a, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0, o.y)).a);
                    if (a > 0.5) return half4(_OutlineColor.rgb, input.color.a * _OutlineColor.a);
                }

                const half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv);
                const half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv));
                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, main.a, mask, normalTS, surfaceData);
                InitializeInputData(uv, input.lightingUV, inputData);
                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }

        // Passe des normales : relief des sprites sous les lumières 2D (normal maps
        // générées par TileSets / Res). Reprise de Sprite-Lit-Default d'URP 17.
        Pass
        {
            Tags { "LightMode" = "NormalsRendering" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex NormalsRenderingVertex
            #pragma fragment NormalsRenderingFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_NORMALS_INPUTS
                float4 color        : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_NORMALS_OUTPUTS
                half4   color           : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            // même mise en page que les autres passes (compatibilité SRP Batcher)
            CBUFFER_START(UnityPerMaterial)
                            half4 _Color;
                            float _OutlineSize;
                            half4 _OutlineColor;
                            float _WindStrength;
                            float _WindSpeed;
                            float _WindHeight;
                            float _WindTop;
                            float _WindDir;
                        CBUFFER_END

            Varyings NormalsRenderingVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonNormalsVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 NormalsRenderingFragment(Varyings input) : SV_Target
            {
                SetUpSpriteInstanceProperties();
                return CommonNormalsFragment(input, input.color);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue" = "Transparent" "RenderType" = "Transparent" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; UNITY_SKINNED_VERTEX_INPUTS };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _OutlineSize;
                half4 _OutlineColor;
                float _WindStrength;
                float _WindSpeed;
                float _WindHeight;
                float _WindTop;
                float _WindDir;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target { return CommonUnlitFragment(input, input.color); }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
