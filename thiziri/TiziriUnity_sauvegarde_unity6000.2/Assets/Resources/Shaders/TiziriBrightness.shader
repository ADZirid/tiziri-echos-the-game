// Luminosité de l'image du monde (Paramètres > Affichage).
// Courbe gamma : éclaircit ou assombrit les tons moyens sans délaver les noirs ni brûler les blancs.
Shader "Hidden/Tiziri/Brightness"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Gamma ("Gamma", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Overlay" "IgnoreProjector" = "True" "RenderType" = "Opaque" }
        Cull Off ZWrite Off ZTest Always Lighting Off
        Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Gamma;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                c.rgb = pow(saturate(c.rgb), 1.0 / max(_Gamma, 0.05));
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
