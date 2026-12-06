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

            float FoilHash(float2 p)
            {
                return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);
            }

            float FoilNoise(float2 p)
            {
                float2 g=floor(p);
                float2 f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(FoilHash(g),FoilHash(g+float2(1.,0.)),f.x),
                    lerp(FoilHash(g+float2(0.,1.)),FoilHash(g+float2(1.,1.)),f.x),f.y);
            }

            // Distance to the part of the coin's curved route already traversed.
            float Scrape(float2 uv, float2 from, float2 to, float radius, float phase)
            {
                if (phase<=0.) return 2.;
                const float2 metric=float2(1.33,1.);
                float2 a=uv*metric-from*metric;
                float2 d=(to-from)*metric;
                float advance=saturate(dot(a,d)/max(dot(d,d),.0001));
                advance=min(advance,phase);
                float pressure=radius*(.29+.71*smoothstep(0.,.32,phase))*(1.+.33*smoothstep(.61,1.,_ScratchProgress));
                return length(a-d*advance)-pressure;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                fixed4 foil = tex2D(_MainTex, float2(.04,.63) + uv * float2(.24,.27));
                foil.rgb = lerp(foil.rgb, float3(.91,.855,.73), .22);
                float erase = 0;
                if (_ScratchProgress > 0)
                {
                    // One overlapping, uneven scrub. Each arc joins the previous
                    // one and pressures the foil differently, rather than clearing rows.
                    float t=_ScratchProgress;
                    float2 p=uv+.035*float2(FoilNoise(uv*8.+4.)-.5,FoilNoise(uv*7.+19.)-.5);
                    float d=Scrape(p,float2(.28,.40),float2(.42,.52),.14,saturate(t/.16));
                    d=min(d,Scrape(p,float2(.40,.50),float2(.58,.65),.18,saturate((t-.085)/.17)));
                    d=min(d,Scrape(p,float2(.55,.65),float2(.71,.60),.19,saturate((t-.17)/.17)));
                    d=min(d,Scrape(p,float2(.71,.58),float2(.66,.38),.22,saturate((t-.25)/.17)));
                    d=min(d,Scrape(p,float2(.65,.40),float2(.67,.26),.20,saturate((t-.33)/.16)));
                    d=min(d,Scrape(p,float2(.64,.28),float2(.43,.29),.23,saturate((t-.41)/.16)));
                    d=min(d,Scrape(p,float2(.44,.29),float2(.27,.39),.20,saturate((t-.50)/.16)));
                    d=min(d,Scrape(p,float2(.27,.37),float2(.27,.63),.21,saturate((t-.58)/.15)));
                    d=min(d,Scrape(p,float2(.26,.61),float2(.42,.75),.19,saturate((t-.67)/.16)));
                    d=min(d,Scrape(p,float2(.40,.73),float2(.62,.73),.20,saturate((t-.76)/.15)));
                    d=min(d,Scrape(p,float2(.61,.71),float2(.72,.53),.23,saturate((t-.85)/.15)));

                    // Coarse tears and fine flakes stay attached to the same places
                    // while the front of the scratch moves past them.
                    float grain=FoilHash(floor(uv*float2(270.,187.)));
                    float fracture=(FoilNoise(uv*17.+3.)-.5)*.10 +
                        (FoilNoise(uv*61.+11.)-.5)*.048 + (grain-.5)*.019;
                    erase=1.-smoothstep(-.010,.007,d+fracture);
                    float crumbs=step(.992,grain)*(1.-smoothstep(.004,.028,abs(d)));
                    erase*=1.-.55*crumbs;
                }
                foil.a *= 1.-erase;
                return foil*i.color;
            }
            ENDCG
        }
    }
}
