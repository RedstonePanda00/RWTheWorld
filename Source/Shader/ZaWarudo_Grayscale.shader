// ZaWarudo_Grayscale.shader
// Full-screen cold gray manga-line time-stop overlay.

Shader "TimeStop/ZaWarudo_Grayscale"
{
    Properties
    {
        _GrayAmount    ("Gray Amount", Range(0, 1)) = 0
        _SweepProgress ("Sweep Progress", Range(0, 1)) = 0
        _CenterUV      ("Center UV", Vector) = (0.5, 0.5, 0, 0)
        _Tint          ("Gray Tint", Color) = (0.86, 0.88, 0.96, 1)
        _Brightness    ("Brightness", Range(0.5, 1.5)) = 0.98
        _Contrast      ("Contrast", Range(0.5, 2.0)) = 1.25
        _InkStrength   ("Ink Strength", Range(0, 2)) = 1.15
        _LineThreshold ("Line Threshold", Range(0.01, 0.3)) = 0.08
    }

    SubShader
    {
        Tags { "Queue" = "Overlay+1" "RenderType" = "Transparent" }
        GrabPass { "_ZaWarudoGrayGrab" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _ZaWarudoGrayGrab;
            float4 _ZaWarudoGrayGrab_TexelSize;

            float _GrayAmount;
            float _SweepProgress;
            float4 _CenterUV;
            float4 _Tint;
            float _Brightness;
            float _Contrast;
            float _InkStrength;
            float _LineThreshold;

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

            fixed4 SampleGrab(float4 grabPos, float2 texelOffset)
            {
                float4 p = grabPos;
                p.xy += texelOffset * _ZaWarudoGrayGrab_TexelSize.xy * p.w;
                return tex2Dproj(_ZaWarudoGrayGrab, UNITY_PROJ_COORD(p));
            }

            float Luma(float3 color)
            {
                return dot(color, float3(0.2126, 0.7152, 0.0722));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 screenUV = i.uv;
                float aspect = Aspect();
                float2 delta = screenUV - _CenterUV.xy;
                delta.x *= aspect;

                float dist = length(delta);
                float maxR = MaxRadius();
                float sweepRadius = lerp(maxR, 0.0, smoothstep(0.0, 1.0, _SweepProgress));
                float swept = smoothstep(sweepRadius - maxR * 0.025, sweepRadius + maxR * 0.025, dist);
                swept = max(swept, step(0.995, _SweepProgress));

                fixed4 src = SampleGrab(i.grabPos, float2(0.0, 0.0));

                float lumR = Luma(SampleGrab(i.grabPos, float2(1.0, 0.0)).rgb);
                float lumL = Luma(SampleGrab(i.grabPos, float2(-1.0, 0.0)).rgb);
                float lumU = Luma(SampleGrab(i.grabPos, float2(0.0, 1.0)).rgb);
                float lumD = Luma(SampleGrab(i.grabPos, float2(0.0, -1.0)).rgb);

                float edge = abs(lumR - lumL) + abs(lumU - lumD);
                edge = smoothstep(_LineThreshold, _LineThreshold * 2.8, edge * _InkStrength);

                float3 adjusted = (src.rgb - 0.5) * _Contrast + 0.5;
                adjusted *= _Brightness;
                adjusted = saturate(adjusted);

                float grayLum = Luma(adjusted);
                float3 gray = grayLum * _Tint.rgb;
                gray = lerp(gray, float3(0.02, 0.025, 0.04), edge);

                float hatch = sin((screenUV.x + screenUV.y) * _ScreenParams.y * 0.85);
                float hatchMask = smoothstep(0.35, 1.0, hatch) * saturate(1.0 - grayLum) * 0.13;
                gray = saturate(gray - hatchMask * swept);

                float amount = saturate(_GrayAmount * swept);
                float3 result = lerp(src.rgb, gray, amount);
                return fixed4(result, amount);
            }
            ENDCG
        }
    }
}
