Shader "Custom/PixelWater"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}

        [Header(Colors)]
        _WaterColor   ("Water",          Color) = (0.30, 0.68, 0.94, 1)
        _WaterDark    ("Water donker",   Color) = (0.24, 0.60, 0.90, 1)
        _PatchLight   ("Vlek licht",     Color) = (0.50, 0.80, 0.98, 1)
        _PatchLighter ("Vlek lichter",   Color) = (0.75, 0.92, 1.00, 1)
        _PatchWhite   ("Vlek wit",       Color) = (0.92, 0.98, 1.00, 1)

        [Header(Pixels)]
        _PixelsPerUnit ("Pixels per unit", Float) = 32

        [Header(Patches)]
        _CellSize   ("Afstand tussen vlekken (units)", Float) = 5
        _Density    ("Hoeveel plekken hebben een vlek", Range(0.1, 1)) = 0.55
        _PatchSize  ("Vlek grootte", Range(0.3, 1)) = 0.8
        _Squash     ("Vlek hoogte t.o.v. breedte", Range(0.2, 1)) = 0.4
        _Ragged     ("Ruwe randen", Range(0, 1.2)) = 0.5
        _MinPeriod  ("Kortste levensduur (sec)", Float) = 4
        _MaxPeriod  ("Langste levensduur (sec)", Float) = 9
        _SmallPatches ("Kleine vlekjes (hoeveelheid)", Range(0, 1)) = 0.4

        [Header(Details)]
        _Streaks ("Streepjes", Range(0, 0.6)) = 0.25
        _Drift   ("Trage drift", Float) = 0.02
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;

                half4 _WaterColor;
                half4 _WaterDark;
                half4 _PatchLight;
                half4 _PatchLighter;
                half4 _PatchWhite;

                float _PixelsPerUnit;

                float _CellSize;
                float _Density;
                float _PatchSize;
                float _Squash;
                float _Ragged;
                float _MinPeriod;
                float _MaxPeriod;
                float _SmallPatches;

                float _Streaks;
                float _Drift;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 color : COLOR;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Dambordpatroon (4x4) voor pixel-art overgangen
            float Bayer2(float2 a)
            {
                a = floor(a);
                return frac(a.x / 2.0 + a.y * a.y * 0.75);
            }

            float Bayer4(float2 a)
            {
                return Bayer2(0.5 * a) * 0.25 + Bayer2(a);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 worldPos = TransformObjectToWorld(IN.positionOS);
                OUT.positionCS = TransformWorldToHClip(worldPos);
                OUT.world = worldPos.xy;
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color;
                return OUT;
            }

            // Geeft 0..3 terug: 0 = geen vlek, 3 = wit midden van een vlek.
            // Elke cel heeft een vlek die groeit en krimpt en daarna
            // op een nieuwe plek en met nieuwe grootte terugkomt.
            float PatchLevel(float2 p, float2 px, float cs, float seed, float t,
                             float density, float sizeMul)
            {
                float best = 0.0;
                float2 baseCell = floor(p / cs);
                float2 sd = float2(seed, seed * 1.7);
                float dith = Bayer4(px) - 0.47;

                [unroll]
                for (int j = -1; j <= 1; j++)
                {
                    [unroll]
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 cell = baseCell + float2(i, j);

                        float per = lerp(_MinPeriod, _MaxPeriod, hash21(cell + sd + 3.1));
                        float tt = t / per + hash21(cell + sd + 7.7) * 10.0;
                        float cycle = floor(tt);
                        float life = frac(tt);

                        float2 id = cell + sd + cycle * float2(0.37, 0.71);

                        if (hash21(id + 0.5) < density)
                        {
                            // Groeit en krimpt in 5 stapjes
                            float env = sin(life * 3.14159265);
                            env = floor(env * 5.0 + 0.5) / 5.0;

                            if (env > 0.0)
                            {
                                float2 pos = (cell + 0.1 + 0.8 * float2(hash21(id + 1.3), hash21(id + 2.9))) * cs;
                                float rx = cs * _PatchSize * sizeMul * (0.5 + 0.5 * hash21(id + 4.1));
                                float ry = rx * _Squash;

                                float d = length((p - pos) / float2(rx, ry));

                                // Ruwe rand + dither
                                d += (Noise(p * 1.2 + id * 7.3) - 0.5) * _Ragged;
                                d += dith * 0.22;
                                d /= env;

                                float lvl = d < 0.4 ? 3.0 : (d < 0.65 ? 2.0 : (d < 0.95 ? 1.0 : 0.0));
                                best = max(best, lvl);
                            }
                        }
                    }
                }
                return best;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float ppu = max(_PixelsPerUnit, 1.0);

                // Alles in hele pixels, op wereldpositie
                float2 w = IN.world + float2(t * _Drift, 0.0);
                float2 p = floor(w * ppu) / ppu;
                float2 px = floor(w * ppu);

                float dith = Bayer4(px) - 0.47;

                // Basis: water met subtiele grote donkere vlakken
                half4 c = _WaterColor;
                float big = Noise(p * 0.2 + float2(t * 0.01, 0.0));
                if (big + dith * 0.08 > 0.62) c = _WaterDark;

                // Kleine streepjes die aan en uit gaan
                float2 sc = float2(26.0, 11.0);
                float2 cp = floor(px / sc);
                float2 loc = px - cp * sc;
                float sr = hash21(cp + 71.3);
                float len = 4.0 + floor(hash21(cp + 3.3) * 7.0);
                float sx = floor(hash21(cp + 5.5) * (sc.x - len));
                float sy = floor(hash21(cp + 9.9) * sc.y);
                if (sr < _Streaks && abs(loc.y - sy) < 0.5 && loc.x >= sx && loc.x < sx + len
                    && sin(t * 0.9 + sr * 60.0) > -0.2)
                    c = _PatchLight;

                // Vlekken: grote en kleine laag
                float lvl = PatchLevel(p, px, _CellSize, 0.0, t, _Density, 1.0);
                float lvlS = PatchLevel(p + 31.7, px, _CellSize * 0.5, 9.0, t * 1.2, _SmallPatches, 0.7);
                lvl = max(lvl, lvlS);

                if (lvl >= 3.0)      c = _PatchWhite;
                else if (lvl >= 2.0) c = _PatchLighter;
                else if (lvl >= 1.0) c = _PatchLight;

                // Sprite alpha (nodig voor de Sprite Renderer)
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                c.a = sprite.a * IN.color.a;

                return c;
            }

            ENDHLSL
        }
    }
}