// Passe finale : image du monde (320x180) affichée à l'écran.
//  · luminosité (courbe gamma, réglage du joueur) ;
//  · chaleur du désert : l'air ondule, surtout près de l'horizon (bas de l'image),
//    avec un décalage arrondi au pixel pour rester « pixel art » ;
//  · volet de transition à motif berbère (losanges qui se referment) ;
//  · dissolutions des Échos : sable qui s'envole (Ahaggar), écume qui monte (Corniche).
// Shader sans dépendance au pipeline (dessiné par Graphics.DrawTexture).
Shader "Hidden/Tiziri/Composite"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Gamma ("Gamma", Float) = 1
        _Heat ("Chaleur", Float) = 0
        _Wipe ("Volet", Float) = 0
        _WipeColor ("Couleur du volet", Color) = (0.1, 0.08, 0.14, 1)
        _WipeStyle ("Motif du volet", Float) = 0
        _Res ("Résolution", Vector) = (320, 180, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Opaque" }
        Cull Off ZWrite Off ZTest Always Lighting Off Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Gamma, _Heat, _Wipe, _WipeStyle; float4 _WipeColor, _Res;
            // bruit de valeur au pixel près (pas de texture : le shader reste autonome)
            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i), b = hash21(i + float2(1, 0)), c = hash21(i + float2(0, 1)), d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                if (_Heat > 0)
                {
                    // ondulation horizontale, plus forte en bas (sol brûlant), arrondie au pixel
                    float row = floor(uv.y * _Res.y);
                    float mask = saturate(1.2 - uv.y * 1.5);
                    float wave = sin(row * 0.55 + _Time.y * 6.0) + 0.5 * sin(row * 1.3 - _Time.y * 4.3);
                    uv.x += round(wave * _Heat * mask * 1.5) / _Res.x;
                }
                fixed4 c = tex2D(_MainTex, uv);
                c.rgb = pow(saturate(c.rgb), 1.0 / max(_Gamma, 0.05));
                if (_Wipe > 0 && _WipeStyle > 0.5)
                {
                    // dissolution en grains de 2 px : bruit fin + grandes taches
                    float2 px = floor(uv * _Res.xy / 2.0);
                    float n;
                    float3 fill, edge;
                    if (_WipeStyle < 1.5)
                    {
                        // sable : emporté par le vent d'ouest, du bord gauche vers la droite
                        n = hash21(px) * 0.35 + vnoise(px / float2(14.0, 7.0)) * 0.45 + uv.x * 0.2;
                        fill = float3(0.30, 0.15, 0.10); edge = float3(0.89, 0.62, 0.38);
                    }
                    else
                    {
                        // écume : bulles qui montent depuis le bas de l'image
                        n = hash21(px) * 0.25 + vnoise(px / 6.0) * 0.5 + (1.0 - uv.y) * 0.25;
                        fill = float3(0.06, 0.22, 0.26); edge = float3(0.86, 0.96, 0.92);
                    }
                    float k = _Wipe * 1.25 - 0.1;
                    if (n < k) c.rgb = fill;
                    else if (n < k + 0.07) c.rgb = edge;
                }
                else if (_Wipe > 0)
                {
                    // grille de losanges : chaque losange se remplit selon sa distance au centre
                    float2 p = uv * _Res.xy / 20.0;
                    float2 cell = floor(p), f = frac(p) - 0.5;
                    float d = abs(f.x) + abs(f.y);
                    float order = length((cell + 0.5) / (_Res.xy / 20.0) - 0.5) * 1.4;
                    float k = saturate(_Wipe * 2.2 - order);
                    if (d < k * 0.75) c.rgb = _WipeColor.rgb;
                }
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
