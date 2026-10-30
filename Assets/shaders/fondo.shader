Shader "Fondo/AuroraAbstracta"
{
    Properties
    {
        _ColorOscuro ("Color oscuro", Color) = (0.01, 0.04, 0.07, 1)
        _ColorMedio  ("Color medio",  Color) = (0.0, 0.35, 0.5, 1)
        _ColorBrillo ("Color brillo", Color) = (0.35, 0.95, 1.0, 1)
        _ColorAcento ("Color acento", Color) = (0.1, 0.9, 0.55, 1)
        _Velocidad   ("Velocidad",   Range(0, 2))   = 0.35
        _Escala      ("Escala",      Range(0.3, 4)) = 1.2
        _Distorsion  ("Distorsion",  Range(0, 6))   = 3
        _Brillo      ("Brillo",      Range(0.3, 2)) = 1
        _Vineta      ("Vineta",      Range(0, 1))   = 0.6
        _CapaCercana ("Capa cercana (0 = desactivada)", Range(0, 1)) = 0.6
        _ParallaxLejos ("Paralaje lejano (lo pone el script)", Vector) = (0, 0, 0, 0)
        _ParallaxCerca ("Paralaje cercano (lo pone el script)", Vector) = (0, 0, 0, 0)
        _Aspect      ("Aspect (lo pone el script)", Float) = 1.78
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ColorOscuro, _ColorMedio, _ColorBrillo, _ColorAcento;
            float _Velocidad, _Escala, _Distorsion, _Brillo, _Vineta, _Aspect, _CapaCercana;
            float4 _ParallaxLejos, _ParallaxCerca;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f     { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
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
                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));
                float2 u = f * f * f * (f * (f * 6 - 15) + 10);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float v = 0;
                float a = 0.5;
                float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);
                for (int k = 0; k < 4; k++)
                {
                    v += a * noise(p);
                    p = mul(rot, p) * 2.0 + 17.0;
                    a *= 0.5;
                }
                return v;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv - 0.5;
                uv.x *= _Aspect;
                float2 p = uv * _Escala * 2.0;
                float t = _Time.y * _Velocidad;

                // ---------- Capa lejana: la aurora (se desplaza poco) ----------
                float2 pl = p + _ParallaxLejos.xy * _Escala;
                float2 q = float2(fbm(pl + t * 0.30),
                                  fbm(pl + float2(5.2, 1.3) - t * 0.25));
                float2 r = float2(fbm(pl + _Distorsion * q + float2(1.7, 9.2) + t * 0.20),
                                  fbm(pl + _Distorsion * q + float2(8.3, 2.8) - t * 0.15));
                float f = fbm(pl + _Distorsion * r);
                f = saturate((f - 0.2) * 1.6);

                float3 col = lerp(_ColorOscuro.rgb, _ColorMedio.rgb, smoothstep(0.15, 0.55, f));
                col = lerp(col, _ColorBrillo.rgb, smoothstep(0.5, 0.95, f));
                float g = smoothstep(0.35, 0.75, q.x) * smoothstep(0.3, 0.6, f);
                col = lerp(col, _ColorAcento.rgb, g * 0.7);

                // ---------- Capa cercana: volutas que se desplazan más ----------
                if (_CapaCercana > 0.001)
                {
                    float2 pc = (p + _ParallaxCerca.xy * _Escala) * 1.4 + float2(40.0, 7.0);
                    float2 qn = float2(fbm(pc + t * 0.45),
                                       fbm(pc + float2(3.1, 7.7) - t * 0.35));
                    float n = fbm(pc + 2.2 * qn);

                    float luz = smoothstep(0.58, 0.9, n);
                    float sombra = smoothstep(0.42, 0.15, n);

                    col = lerp(col, _ColorOscuro.rgb, sombra * 0.55 * _CapaCercana);
                    col = lerp(col, _ColorBrillo.rgb, luz * 0.35 * _CapaCercana);
                }

                // Viñeta
                float2 c = (i.uv - 0.5) * 2.0;
                col *= saturate(1.0 - _Vineta * dot(c, c) * 0.5);

                return fixed4(col * _Brillo, 1);
            }
            ENDCG
        }
    }
}