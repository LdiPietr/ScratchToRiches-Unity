Shader "Scratchaholic/UI/Classico Continuous Print"
{
    Properties { [PerRendererData] _MainTex ("Original Classico print", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 tint : COLOR; };
            struct F { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 tint : COLOR; };
            F vert(V v) { F o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.tint=v.tint; return o; }
            float sampleNoise(float2 p) { return frac(52.9829189*frac(dot(p,float2(.06711056,.00583715)))); }
            fixed4 frag(F i) : SV_Target
            {
                float2 p=float2(i.uv.x,1-i.uv.y)*float2(1056,1200);
                fixed4 original=tex2D(_MainTex,i.uv);
                bool field=p.x>18 && p.x<1038 && p.y>18 && p.y<1182;
                bool keyline=(p.x>=34 && p.x<38) || (p.x>=1018 && p.x<1022) ||
                    (p.y>=34 && p.y<38) || (p.y>=1162 && p.y<1166);
                bool cream=p.x>=55 && p.x<=1000 && p.y>=385 && p.y<=1103;
                bool footer=p.x>=59 && p.x<=997 && p.y>=1121 && p.y<=1171;
                if (!field || keyline || cream || footer) return original*i.tint;

                // One pole for the entire sheet: rays continue behind the cream
                // well and reappear on its sides, without a pasted header band.
                float2 d=p-float2(528,252);
                float turns=atan2(d.y,d.x)*.15915494;
                float sector=frac(turns*26+.18);
                float edge=min(sector,1-sector);
                float aa=clamp(2.07*length(fwidth(d))/max(1.0,length(d)),.008,.20);
                float ray=1-smoothstep(.205-aa,.205+aa,edge);
                float3 red=tex2D(_MainTex,float2(472.0/1056.0,1.0-57.0/1200.0)).rgb;
                float3 ochre=tex2D(_MainTex,float2(634.0/1056.0,1.0-55.0/1200.0)).rgb;
                // Keep the intended pigment order even if texture import changes.
                float redWeight=dot(red,float3(.21,.72,.07));
                float goldWeight=dot(ochre,float3(.21,.72,.07));
                if (redWeight>goldWeight) { float3 swap=red;red=ochre;ochre=swap; }
                float grain=(sampleNoise(floor(p))-.5)*.032;
                float3 pigment=lerp(red,ochre,ray*.82);
                return fixed4(saturate(pigment*(.99+.07*saturate(p.y/1200))+grain),1)*i.tint;
            }
            ENDCG
        }
    }
}