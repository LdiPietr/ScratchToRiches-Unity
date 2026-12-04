Shader "Scratchaholic/CRT Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Intensity ("CRT intensity", Range(0,1)) = 0.8
        _Scanlines ("Scanline depth", Range(0,0.4)) = 0.16
        _LinePitch ("Scanline pitch (pixels)", Range(2,6)) = 3
        _Vignette ("Tube edge shading", Range(0,0.5)) = 0.20
        _Phosphor ("RGB phosphor mask", Range(0,0.15)) = 0.045
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend DstColor Zero
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            float _Intensity, _Scanlines, _LinePitch, _Vignette, _Phosphor;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 vertex : SV_POSITION; float4 screen : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.vertex);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float2 px = uv * _ScreenParams.xy;
                // Static, pixel-spaced scanlines: no flicker or temporal noise.
                float pitch = max(2.0, _LinePitch);
                float scan = 0.5 + 0.5 * cos(6.2831853 * px.y / pitch);
                float2 p = abs(uv * 2.0 - 1.0);
                // Rounded tube shading, without warping pointer coordinates.
                float edge = smoothstep(0.52, 1.10, length(p * float2(0.82, 0.92)));
                float beam = 1.0 - _Scanlines * scan;
                float shade = 1.0 - _Vignette * edge;
                float phase = floor(fmod(floor(px.x), 3.0));
                float3 phosphor = 1.0 - _Phosphor * (1.0 - float3(
                    1.0 - step(0.5, abs(phase)),
                    1.0 - step(0.5, abs(phase - 1.0)),
                    1.0 - step(0.5, abs(phase - 2.0))));
                return fixed4(lerp(float3(1,1,1), beam * shade * phosphor, saturate(_Intensity)), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
