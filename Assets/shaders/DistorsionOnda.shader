Shader "Hidden/DistorsionOnda"
{
    // Distorsión de pantalla en forma de anillo. Para usarlo con el "Full Screen Pass Renderer Feature" de URP.
    // Los valores los pone el script OndaEmpuje como variables globales (_OndaA y _OndaB).
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "DistorsionOnda"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _OndaA;   // xy = centro (viewport 0-1), z = radio (en alturas de pantalla), w = grosor (en alturas de pantalla)
            float4 _OndaB;   // x = intensidad, y = aspect (ancho / alto)

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                float intensidad = _OndaB.x;
                if (intensidad <= 0.00001)
                    return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float aspect = max(_OndaB.y, 0.01);
                float grosor = max(_OndaA.w, 0.001);

                // Distancia al centro de la onda, corregida por el aspect para que el anillo sea redondo
                float2 d = uv - _OndaA.xy;
                d.x *= aspect;
                float dist = length(d);
                float2 dirN = dist > 0.0001 ? d / dist : float2(0.0, 0.0);
                float2 dirUV = float2(dirN.x / aspect, dirN.y);   // de vuelta al espacio uv

                // Perfil de la onda: refracción en el frente y pequeñas ondulaciones detrás
                float x = (dist - _OndaA.z) / grosor;
                float env = exp(-x * x);
                float perfil = x * env * 1.65;
                float rizado = sin(x * 4.0) * exp(-x * x * 0.35) * 0.25;
                float desplaz = (perfil + rizado) * intensidad;

                // Aberración cromática leve: cada canal se desplaza un poco distinto
                float2 uvR = uv - dirUV * desplaz * 1.25;
                float2 uvG = uv - dirUV * desplaz;
                float2 uvB = uv - dirUV * desplaz * 0.75;

                half r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uvR).r;
                half g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uvG).g;
                half b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uvB).b;

                half3 col = half3(r, g, b);
                col *= 1.0 + env * intensidad * 2.0;   // un ligero destello en el frente

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
