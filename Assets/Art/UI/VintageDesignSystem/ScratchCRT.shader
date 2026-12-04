Shader "Scratchaholic/CRT Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Intensity ("CRT intensity", Range(0,1)) = 0.82
        _Scanlines ("Scanline depth", Range(0,0.4)) = 0.24
        _LinePitch ("Scanline pitch (pixels)", Range(2,6)) = 3
        _Vignette ("Tube edge shading", Range(0,0.5)) = 0.22
        _Phosphor ("RGB phosphor mask", Range(0,0.15)) = 0.035
        _Brightness ("Brightness compensation", Range(0,0.15)) = 0.035
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        ZTest Always
        // Both blend terms multiply source and destination; 0.5 is identity.
        // This permits slight brightness compensation without source RGB > 1.
        Blend DstColor SrcColor
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            float _Intensity, _Scanlines, _LinePitch, _Vignette, _Phosphor, _Brightness;
            // Global controls are not material properties: no shared asset mutation.
            float _ScratchCRTStrength, _ScratchCRTOverride;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 vertex : SV_POSITION; float4 screen : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.vertex);
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float2 px = uv * _ScreenParams.xy;
                // Broad, static scanlines; reduce detail at low resolutions to protect text.
                float detail = lerp(0.55, 1.0, smoothstep(480.0, 1080.0, _ScreenParams.y));
                float pitch = max(2.0, _LinePitch);
                float scan = 0.5 + 0.5 * cos(6.2831853 * px.y / pitch);
                float2 p = abs(uv * 2.0 - 1.0);
                // Rounded tube shading, without warping pointer coordinates.
                float edge = smoothstep(0.62, 1.22, length(p * float2(0.82, 0.92)));
                float beam = 1.0 - _Scanlines * detail * scan;
                float shade = 1.0 - _Vignette * edge;
                float phase = floor(fmod(floor(px.x), 3.0));
                float maskDetail = smoothstep(540.0, 1080.0, _ScreenParams.y);
                float3 phosphor = 1.0 - _Phosphor * maskDetail * (1.0 - float3(
                    1.0 - step(0.5, abs(phase)),
                    1.0 - step(0.5, abs(phase - 1.0)),
                    1.0 - step(0.5, abs(phase - 2.0))));
                // Neutral when disabled; gentle warm bias and brightness compensation.
                // No blur, screen copy, geometric warp or temporal flicker.
                float gain = 1.0 + _Brightness * detail;
                float3 warm = float3(1.0, 0.998, 0.99);
                float3 factor = beam * shade * phosphor * gain * warm;
                float strength = saturate(lerp(_Intensity, _ScratchCRTStrength, saturate(_ScratchCRTOverride)));
                return half4(0.5 * lerp(float3(1,1,1), factor, strength), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
