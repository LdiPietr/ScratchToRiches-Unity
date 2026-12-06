Shader "Scratchaholic/UI/Title Foil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Classico foil", 2D) = "white" {}
        _ScratchProgress ("Scratch progress", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct AppData { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            float _ScratchProgress;

            Varyings vert(AppData v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                fixed4 foil = tex2D(_MainTex, float2(.04,.63) + uv * float2(.24,.27));
                foil.rgb = lerp(foil.rgb, float3(.91,.855,.73), .22);
                float erase = 0;
                if (_ScratchProgress > 0)
                {
                    // Three uneven strokes, removing the foil rather than swapping screens or tinting it.
                    float fleck = frac(sin(dot(floor(uv*float2(310,70)),float2(12.9898,78.233)))*43758.5453);
                    [unroll] for (int k=0;k<3;k++)
                    {
                        float t = saturate((_ScratchProgress-float(k)*.13)/.70);
                        float y = .23 + float(k)*.25 + .115*uv.x +
                            .025*sin(uv.x*38+k*4.) + .015*sin(uv.x*95+k*1.7);
                        float tail = smoothstep(.012,.036,uv.x);
                        float tip = smoothstep(-.037,.014,t-uv.x+.013*(fleck-.5));
                        float band = 1.-smoothstep(.085,.132,abs(uv.y-y)+.025*(fleck-.5));
                        if (t > 0) erase = max(erase, tail*tip*band);
                    }
                }
                foil.a *= 1.-erase;
                return foil*i.color;
            }
            ENDCG
        }
    }
}
