// Surface de l'eau des oasis (et des bassins) : posée par-dessus les tuiles d'eau.
// Vagues en bandes horizontales qui glissent, reflets scintillants et légère
// transparence ; tout est calculé en coordonnées du monde puis arrondi à la
// grille de 1/32 d'unité pour garder des pixels nets. Couleur réglable (turquoise).
Shader "Tiziri/URP/Water"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _WaterColor("Couleur de l'eau", Color) = (0.25, 0.88, 0.82, 0.35)
        _FoamColor("Couleur des reflets", Color) = (0.96, 1, 0.98, 0.85)
        _WaveSpeed("Vitesse des vagues", Float) = 0.6
        _WaveScale("Taille des vagues", Float) = 1.0
        _Sparkle("Scintillement", Float) = 1.0
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 worldXY : TEXCOORD0; half4 color : COLOR; };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _WaterColor;
                half4 _FoamColor;
                float _WaveSpeed;
                float _WaveScale;
                float _Sparkle;
            CBUFFER_END

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.worldXY = TransformObjectToWorld(v.positionOS).xy;
                o.color = v.color * _Color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = floor(i.worldXY * 32.0) / 32.0;          // grille de pixels
                float t = _Time.y * _WaveSpeed;
                // bandes de vagues qui ondulent et glissent
                float band = sin((p.y * 6.0 + sin(p.x * 1.7 + t * 2.0) * 0.6) / _WaveScale + t * 3.0);
                float crest = step(0.86, band);
                // reflets : quelques pixels qui s'allument et s'éteignent
                // un reflet = un seul pixel du monde (net en pixel art), plus rare pour garder la même densité
                float2 cell = floor(p * 32.0);
                float h = Hash(cell);
                float sparkle = step(0.992, h) * step(0.5, frac(h * 13.0 + _Time.y * 0.9)) * _Sparkle;
                half4 c = _WaterColor;
                c.rgb = lerp(c.rgb, _FoamColor.rgb, saturate(crest * 0.55 + sparkle));
                c.a = saturate(c.a + crest * 0.25 + sparkle * 0.6);
                c.rgb *= 1.0 + sparkle * 0.6;                       // les reflets nourrissent le bloom
                return c * i.color;
            }
            ENDHLSL
        }
    }
}
