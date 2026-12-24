// Der Boden der Vorschauen - Orbit-Vorschau und Clip-Thumbnails, siehe
// AWPreviewFloor.cs. Ein Quad, ein Pass, alles hier zusammengesetzt:
//
//   Toenung     von _FloorNear nach _FloorFar ueber die Entfernung zur Figur.
//               Laeuft sie aus, ist das der Horizont.
//   Raster      feine Linien je Zelle, grobe je _Grid.y Zellen, rechteckig
//               oder als Ringe mit Speichen. Jede Liniensorte blendet aus,
//               sobald ihre Zellen nur noch ein paar Pixel messen - nah an der
//               Figur stehen die feinen, weiter weg nur die groben, am
//               Horizont keine. Darueber ein Auslauf um die Figur (_GridFade).
//   Achsen      X rot, Z blau, durch den Ursprung; laufen mit dem Raster aus.
//   Schatten    weicher dunkler Fleck unter der Figur.
//
// Bis 2026-11-30 zeichnete der Orbit echte 1-Pixel-Linien als Mesh
// (AWGridRenderer): die liefen bis zum Horizont durch und wurden dort zu
// einem flimmernden Streifen. Pixelgenaue Linien aus fwidth kennen das nicht.
//
// Als ERSTES gezeichnet (Geometry-100), ohne Tiefe und OHNE Mischen: der Boden setzt
// sich selbst mit dem Kamerahintergrund zusammen und schreibt das fertige
// Ergebnis, die Figur deckt ihn danach zu. Noetig fuer die Thumbnails: die
// werden auf transparenten Grund gerendert und als gerade Farbe gespeichert,
// normales Mischen haette dort Farbe * a und Alpha * a hinterlassen.
//
// Ohne LightMode-Tag: so rendert ihn der Built-in Renderer und URP
// gleichermassen (URP nimmt solche Paesse als SRPDefaultUnlit).
Shader "Hidden/AWPreviewFloor"
{
    Properties
    {
        _FloorNear ("Floor near", Color) = (1, 1, 1, 0.05)
        _FloorFar ("Floor far", Color) = (1, 1, 1, 0)
        _FloorFade ("Floor fade (near, far)", Vector) = (3, 7, 0, 0)
        _Minor ("Minor lines", Color) = (1, 1, 1, 0)
        _Major ("Major lines", Color) = (1, 1, 1, 0)
        _Grid ("Grid (cell, major every, circular, spokes)", Vector) = (1, 10, 0, 36)
        _GridFade ("Grid fade (near, far, power)", Vector) = (0, 0, 1, 0)
        _AxisX ("X axis", Color) = (1, 0, 0, 0)
        _AxisZ ("Z axis", Color) = (0, 0, 1, 0)
        _AxisWidth ("Axis width (px)", Float) = 2
        _Origin ("Grid origin (world xz)", Vector) = (0, 0, 0, 0)
        _Center ("Character (world xz)", Vector) = (0, 0, 0, 0)
        _Shadow ("Shadow (radius, strength)", Vector) = (0.5, 0.35, 0, 0)
        _Background ("Camera background", Color) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Geometry-100"
            "RenderType" = "Opaque"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _FloorNear;
            float4 _FloorFar;
            float4 _FloorFade;
            float4 _Minor;
            float4 _Major;
            float4 _Grid;
            float4 _GridFade;
            float4 _AxisX;
            float4 _AxisZ;
            float _AxisWidth;
            float4 _Origin;
            float4 _Center;
            float4 _Shadow;
            float4 _Background;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // "a ueber b" fuer gerade Farben.
            float4 Over(float4 a, float4 b)
            {
                float alpha = a.a + b.a * (1.0 - a.a);
                float3 rgb = (a.rgb * a.a + b.rgb * b.a * (1.0 - a.a)) / max(alpha, 1e-5);
                return float4(rgb, alpha);
            }

            // Zellen pro Pixel -> Sichtbarkeit: ab etwa sieben Pixeln je Zelle
            // voll, unter etwa drei weg. Dichter wuerde es flimmern.
            float Density(float cellsPerPixel)
            {
                return 1.0 - saturate((cellsPerPixel - 0.15) * 4.0);
            }

            // Eine Linie je ganzer Zahl von g, ein bis zwei Pixel breit.
            float Lines1(float g)
            {
                float w = max(fwidth(g), 1e-5);
                float d = abs(frac(g - 0.5) - 0.5) / w;
                return (1.0 - saturate(d)) * Density(w);
            }

            // Senkrechte und waagerechte Linien, jede Richtung mit ihrer
            // eigenen Dichte: flach angeschaut draengen sich die Linien quer
            // zum Blick, die laengs bleiben lesbar.
            float Lines2(float2 g)
            {
                float2 w = max(fwidth(g), 1e-5);
                float2 d = abs(frac(g - 0.5) - 0.5) / w;
                float2 m = (1.0 - saturate(d)) * float2(Density(w.x), Density(w.y));
                return max(m.x, m.y);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                float dist = length(p - _Center.xz);

                float floorT = smoothstep(_FloorFade.x, max(_FloorFade.y, _FloorFade.x + 1e-4), dist);
                float4 c = lerp(_FloorNear, _FloorFar, floorT);

                // Auslauf des Rasters um die Figur; far = 0 heisst: keiner.
                float gridFade = 1.0;
                if (_GridFade.y > 0.0)
                {
                    float t = 1.0 - smoothstep(_GridFade.x, max(_GridFade.y, _GridFade.x + 1e-4), dist);
                    gridFade = pow(saturate(t), max(_GridFade.z, 1e-3));
                }

                float2 q = (p - _Origin.xz) / max(_Grid.x, 1e-5);
                float majorEvery = max(_Grid.y, 1.0);
                float minorMask;
                float majorMask;

                if (_Grid.z < 0.5)
                {
                    minorMask = Lines2(q);
                    majorMask = Lines2(q / majorEvery);
                }
                else
                {
                    float r = length(q);
                    minorMask = Lines1(r);
                    majorMask = Lines1(r / majorEvery);

                    // Speichen: der Winkel springt bei 180 Grad, seine
                    // Ableitung deshalb aus dem stetigen q statt aus fwidth.
                    float spokes = max(_Grid.w, 1.0);
                    float perTurn = spokes / 6.2831853;
                    float a = atan2(q.y, q.x) * perTurn;
                    float wa = length(fwidth(q)) / max(r, 1e-4) * perTurn;
                    float sd = abs(frac(a - 0.5) - 0.5) / max(wa, 1e-5);
                    minorMask = max(minorMask, (1.0 - saturate(sd)) * Density(wa));
                }

                c = Over(float4(_Minor.rgb, _Minor.a * minorMask * gridFade), c);
                c = Over(float4(_Major.rgb, _Major.a * majorMask * gridFade), c);

                // Achsen: die X-Achse ist die Linie z = 0, die Z-Achse x = 0.
                float2 off = abs(p - _Origin.xz) / max(fwidth(p), 1e-5);
                float halfWidth = max(_AxisWidth - 1.0, 0.0) * 0.5;
                float xAxis = 1.0 - saturate(off.y - halfWidth);
                float zAxis = 1.0 - saturate(off.x - halfWidth);
                c = Over(float4(_AxisX.rgb, _AxisX.a * xAxis * gridFade), c);
                c = Over(float4(_AxisZ.rgb, _AxisZ.a * zAxis * gridFade), c);

                float s = dist / max(_Shadow.x, 1e-5);
                float shadow = _Shadow.y * (1.0 - smoothstep(0.0, 1.0, s));
                c = Over(float4(0, 0, 0, shadow), c);

                return Over(c, _Background);
            }
            ENDCG
        }
    }
}
