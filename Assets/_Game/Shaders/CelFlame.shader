// The ship's flame (#81): three flat bands of cel fire with ragged tongues, bending when the ship turns.
// FlameView draws it on a mesh whose uv is (across the cone -1..1, distance from the ship 0..1), so the
// fire lines up with the area that pushes rocks. The look comes from the drawings in Docs/ship/dragon.
Shader "Kng Chak/Cel Flame"
{
    Properties
    {
        _Outer ("Outer band", Color) = (0.75, 0.15, 0.05, 1)
        _Middle ("Middle band", Color) = (1, 0.35, 0.12, 1)
        _Core ("Core", Color) = (1, 0.69, 0.25, 1)
        _HalfCone ("Half the cone, in radians", Float) = 0.436
        _Bend ("Bend at the tip, in radians", Float) = 0
        _Start ("Where the fire starts, 0-1 of the reach", Range(0, 0.95)) = 0.17
        _Tongues ("Tongue count, 1 = a 50 degree cone", Float) = 1
        [Header(For UiFlame)]
        _Shaped ("1 = the mesh already has the cone shape", Float) = 0
        _ExtraTime ("Seconds to add to the clock, which stops while the game is paused", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [_ZTest]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Outer, _Middle, _Core;
            float _HalfCone, _Bend, _Start, _Tongues, _Shaped, _ExtraTime;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float angle = v.uv.x * _HalfCone + _Bend * v.uv.y * v.uv.y; // the tip lags the most
                float3 cone = float3(sin(angle) * v.uv.y, -cos(angle) * v.uv.y, 0);
                o.pos = UnityObjectToClipPos(float4(_Shaped > 0.5 ? v.vertex.xyz : cone, 1));
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float noise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }

            // Sharp tongues side by side, each with its own length, 0-1
            float tongues(float across, float count, float seed, float time)
            {
                float x = across * count + seed + 0.35 * sin(time * 3 + seed);
                float i = floor(x), f = x - i;
                float tip = 0.35 + 0.3 * hash(float2(i, seed));
                float saw = saturate(f < tip ? f / tip : (1 - f) / (1 - tip));
                return pow(saw, 1.3) * (0.45 + 0.55 * hash(float2(i, seed + 1)) * (0.8 + 0.2 * sin(time * 9 + i * 2.3)));
            }

            // How much of the pixel one band covers. t runs from the tail (0) to the reach (1).
            float band(float across, float t, float width, float body, float tongue, float count, float seed, float time)
            {
                float side = abs(across);
                float middle = side / max(width, 0.001);
                float tip = body - 0.06 * middle * middle + tongue * tongues(across, count * _Tongues, seed, time);
                float along = t / max(tip, 0.001);
                float limit = width * (1 - 0.05 * along * along);
                return saturate((tip - t) / max(fwidth(t), 0.0001) + 0.5)
                     * saturate((limit - side) / max(fwidth(across), 0.0001) + 0.5);
            }

            float4 frag(v2f i) : SV_Target
            {
                float r = i.uv.y, time = fmod(_Time.y + _ExtraTime, 200);
                float t = saturate((r - _Start) / (1 - _Start));
                float across = i.uv.x + (noise(float2(i.uv.x * 5 + 3, r * 5 - time * 5)) - 0.5) * 0.12 * t;

                // narrow at the tail, then the whole cone, with notches running along the sides
                float width = pow(saturate(t * 4), 0.8) - 0.05 * frac(t * 7 - time * 2.5) * saturate(t * 3);

                float outer = band(across, t, width, 0.74, 0.26, 7, 0, time) * step(_Start, r);
                float middle = band(across, t, width * 0.80, 0.46, 0.27, 5, 7, time + 1);
                float core = band(across, t, width * 0.55, 0.24, 0.20, 4, 14, time + 2);

                float4 c = lerp(lerp(_Outer, _Middle, middle), _Core, core);
                c.a *= outer;
                return c;
            }
            ENDCG
        }
    }
}
