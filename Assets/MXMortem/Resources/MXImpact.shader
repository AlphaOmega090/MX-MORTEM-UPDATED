// SESSION P11 - the jumpscare impact frame: threshold a snapshot of the shot to black and white,
// invert it on alternating frames, and burst thick black speed lines out of the face.
// WebGL safe: no loops with variable bounds, no derivatives, no MRT.
Shader "MX/Impact"
{
    Properties
    {
        _MainTex ("Snapshot", 2D) = "white" {}
        _Center ("Face (viewport xy)", Vector) = (0.5, 0.5, 0, 0)
        _Invert ("Invert", Float) = 0
        _Lines ("Speed lines", Float) = 1
        _Mid ("Exposure midpoint", Float) = 0.4
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Overlay" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Center;
            float _Invert;
            float _Lines;
            float _Mid;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(41.31, 289.17))) * 43758.5453);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 src = tex2D(_MainTex, i.uv).rgb;
                float l = dot(src, float3(0.299, 0.587, 0.114));
                // three steps only: a stamped print, not a soft gradient. The midpoint is measured
                // from this very frame, so a dark corridor and a blown-out closeup both print properly
                float hi = _Mid + 0.09;
                float lo = _Mid - 0.09;
                float t = l > hi ? 1.0 : (l > lo ? 0.55 : 0.0);
                t = lerp(t, 1.0 - t, step(0.5, _Invert));
                float3 col = float3(t, t, t);

                // speed lines: 48 angular wedges, each either a black streak or empty
                float2 d = i.uv - _Center.xy;
                d.x *= 1.78;                       // 16:9, so the burst reads round
                float r = length(d);
                float a = atan2(d.y, d.x);
                float seg = floor((a + 3.14159265) * 7.6394373);   // 48 / 2pi
                float on = step(0.46, hash(float2(seg, 7.0)));
                float r0 = 0.09 + 0.20 * hash(float2(seg, 11.0));
                float r1 = 0.75 + 0.45 * hash(float2(seg, 23.0));
                float band = step(r0, r) * step(r, r1);
                col = lerp(col, float3(0.0, 0.0, 0.0), band * on * saturate(_Lines) * 0.96);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
