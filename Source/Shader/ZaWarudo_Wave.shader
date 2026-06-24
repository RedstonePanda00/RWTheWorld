// ZaWarudo_Wave.shader
// Full-screen blue/purple time-stop expansion, hold, and contraction wave.

Shader "TimeStop/ZaWarudo_Wave"
{
    Properties
    {
        _Progress        ("Progress", Range(0, 1)) = 0
        _CenterUV        ("Center UV", Vector) = (0.5, 0.5, 0, 0)
        _RingWidth       ("Ring Width", Range(0.01, 0.3)) = 0.08
        _WaveColor       ("Wave Color", Color) = (0.25, 0.10, 1.00, 1)
        _GlowColor       ("Glow Color", Color) = (0.78, 0.50, 1.00, 1)
        _EdgeSharp       ("Edge Sharpness", Range(10, 200)) = 85
        _LensStrength    ("Lens Strength", Range(0, 0.12)) = 0.035
        _RippleStrength  ("Ripple Strength", Range(0, 0.12)) = 0.035
        _RippleFrequency ("Ripple Frequency", Range(2, 32)) = 15
        _InnerLensRadius ("Inner Lens Radius", Range(0.02, 0.5)) = 0.18
    }

    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" }
        GrabPass { "_ZaWarudoWaveGrab" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _ZaWarudoWaveGrab;
            float4 _ZaWarudoWaveGrab_TexelSize;

            float _Progress;
            float4 _CenterUV;
            float _RingWidth;
            float _EdgeSharp;
            float _LensStrength;
            float _RippleStrength;
            float _RippleFrequency;
            float _InnerLensRadius;
            float4 _WaveColor;
            float4 _GlowColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 grabPos : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.grabPos = ComputeGrabScreenPos(o.pos);
                return o;
            }

            float Aspect()
            {
                return _ScreenParams.x / max(_ScreenParams.y, 1.0);
            }

            float2 AspectDelta(float2 uv)
            {
                float2 delta = uv - _CenterUV.xy;
                delta.x *= Aspect();
                return delta;
            }

            float MaxRadius()
            {
                float aspect = Aspect();
                float2 c = _CenterUV.xy;
                float r0 = length((float2(0.0, 0.0) - c) * float2(aspect, 1.0));
                float r1 = length((float2(1.0, 0.0) - c) * float2(aspect, 1.0));
                float r2 = length((float2(0.0, 1.0) - c) * float2(aspect, 1.0));
                float r3 = length((float2(1.0, 1.0) - c) * float2(aspect, 1.0));
                return max(max(r0, r1), max(r2, r3)) * 1.08;
            }

            float Ripple(float angle, float radius01)
            {
                float a = sin(angle * _RippleFrequency + _Progress * 28.0);
                float b = sin(angle * (_RippleFrequency * 0.53) - _Progress * 19.0 + radius01 * 8.0);
                return (a * 0.65 + b * 0.35) * _RippleStrength;
            }

            fixed4 SampleGrab(float4 grabPos, float2 uvOffset)
            {
                float4 p = grabPos;
                p.xy += uvOffset * p.w;
                return tex2Dproj(_ZaWarudoWaveGrab, UNITY_PROJ_COORD(p));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 screenUV = i.uv;
                float2 delta = AspectDelta(screenUV);
                float dist = length(delta);
                float angle = atan2(delta.y, delta.x);
                float maxR = MaxRadius();

                float expandP = saturate(_Progress / 0.45);
                float shrinkP = saturate((_Progress - 0.55) / 0.45);

                float expandR = smoothstep(0.0, 1.0, expandP) * maxR;
                float shrinkR = lerp(maxR, 0.0, smoothstep(0.0, 1.0, shrinkP));
                float radius = lerp(expandR, maxR, step(0.45, _Progress));
                radius = lerp(radius, shrinkR, step(0.55, _Progress));

                float radius01 = saturate(radius / max(maxR, 0.0001));
                float ripple = Ripple(angle, radius01) * maxR;
                float warpedRadius = max(0.0, radius + ripple);
                float ringWidth = _RingWidth * maxR;

                float inside = 1.0 - smoothstep(warpedRadius - ringWidth, warpedRadius + ringWidth, dist);
                float ring = saturate(1.0 - abs(dist - warpedRadius) * _EdgeSharp / max(maxR, 0.0001));
                ring = pow(ring, 2.4);

                float2 dirAspect = dist > 0.0001 ? delta / dist : float2(0.0, 0.0);
                float2 dirUV = float2(dirAspect.x / Aspect(), dirAspect.y);
                float ringDist = abs(dist - warpedRadius) / max(ringWidth, 0.0001);
                float edgeWarp = (1.0 - saturate(ringDist)) * _RippleStrength * 0.7;

                float lensRadius = maxR * _InnerLensRadius;
                float lensMask = 1.0 - smoothstep(lensRadius * 0.75, lensRadius, dist);
                float lensCurve = lensMask * (1.0 - saturate(dist / max(lensRadius, 0.0001)));
                float lensPhaseMask = saturate(inside + ring);
                float2 distortion = dirUV * (_LensStrength * lensCurve * lensPhaseMask - edgeWarp * sin(angle * 3.0 + _Progress * 18.0));

                fixed4 src = SampleGrab(i.grabPos, distortion);

                float3 tinted = src.rgb;
                tinted = lerp(tinted, tinted * _WaveColor.rgb * 1.6 + _WaveColor.rgb * 0.22, inside * 0.78);
                tinted = lerp(tinted, _GlowColor.rgb, ring * 0.72);
                tinted += _GlowColor.rgb * ring * 0.35;

                float alpha = saturate(max(inside * 0.72, ring));
                alpha *= 1.0 - smoothstep(0.97, 1.0, _Progress);

                return fixed4(saturate(tinted), alpha);
            }
            ENDCG
        }
    }
}
