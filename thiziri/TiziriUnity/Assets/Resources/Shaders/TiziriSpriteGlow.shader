// Sprite lumineux (non éclairé) : objets importants, reliques, projectiles magiques.
// La couleur dépasse 1 (HDR) pour nourrir le bloom d'URP ; une auréole d'un ou deux
// pixels entoure la silhouette et respire doucement.
Shader "Tiziri/URP/SpriteGlow"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        [HDR] _GlowColor("Couleur de la lueur", Color) = (1, 0.85, 0.3, 1)
        _GlowIntensity("Intensité", Float) = 1.6
        _GlowSize("Taille de l'auréole (pixels)", Float) = 1.5
        _PulseSpeed("Vitesse de pulsation", Float) = 2.5
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS_SHARED half4 color : COLOR; };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _GlowColor;
                float _GlowIntensity;
                float _GlowSize;
                float _PulseSpeed;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                float pulse = 0.78 + 0.22 * sin(_Time.y * _PulseSpeed);
                if (c.a < 0.5)
                {
                    // auréole : opacité maximale du voisinage (1 puis _GlowSize pixels)
                    float2 t = _MainTex_TexelSize.xy;
                    half a = 0;
                    [unroll] for (int k = 0; k < 8; k++)
                    {
                        float ang = k * 0.785398;
                        float2 d = float2(cos(ang), sin(ang));
                        a = max(a, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + d * t).a);
                        a = max(a, 0.5 * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + d * t * _GlowSize * 1.5).a);
                    }
                    return half4(_GlowColor.rgb * _GlowIntensity * pulse, a * 0.6 * pulse * i.color.a);
                }
                c.rgb *= 1.0 + (_GlowIntensity - 1.0) * 0.35 * pulse;   // le sprite lui-même brille un peu
                return c;
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
