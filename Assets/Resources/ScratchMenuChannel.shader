Shader "Scratchaholic/UI/MenuChannel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Signal ("CRT phases", Vector) = (0,0,0,0)
    }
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

            float4 _Signal; // x: phase, y: 1 for power-off, z: neutral green palette
            struct VertexData { float4 vertex : POSITION; };
            struct FragmentData { float4 vertex : SV_POSITION; float4 screen : TEXCOORD0; };
            FragmentData vert(VertexData v)
            {
                FragmentData o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.vertex);
                return o;
            }

            float noise(float2 uv)
            {
                return frac(52.9829189 * frac(dot(uv,float2(.06711056,.00583715))));
            }

            fixed4 frag(FragmentData i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float t = saturate(_Signal.x);
                float y = abs(uv.y - .5);
                float x = abs(uv.x - .5);

                if (_Signal.y > .5)
                {
                    // Mask the real screen down to a line, then a short streak and a dim dot.
                    float halfHeight = lerp(.55,.0017,smoothstep(.02,.53,t));
                    float halfWidth = lerp(.55,.0025,smoothstep(.47,.80,t));
                    float pixel = .8 / max(1.0,_ScreenParams.y);
                    float inside = (1-smoothstep(halfHeight-pixel,halfHeight+pixel,y)) *
                                   (1-smoothstep(halfWidth-pixel,halfWidth+pixel,x));
                    float bloom = smoothstep(.26,.55,t) * (1-smoothstep(.71,.93,t));
                    float glow = inside * bloom;
                    inside *= 1-smoothstep(.78,.94,t);
                    return fixed4(float3(.62,.85,.67)*glow, saturate(1-inside+glow*.92));
                }

                float hold = smoothstep(0,.40,t) * (1-smoothstep(.60,1,t));
                float linePos = lerp(.95,.05,t);
                float band = 1-smoothstep(.018,.17,abs(uv.y-linePos));
                float scan = .5+.5*cos(uv.y*_ScreenParams.y*1.35);
                float grain = noise(floor(uv*_ScreenParams.xy/2.5) + floor(t*22)*17);
                float3 baseTone = lerp(float3(.038,.056,.045),float3(.15,.26,.18),_Signal.z);
                float brightness = (.012+.14*band)*(.22+.78*grain)*hold;
                return fixed4(baseTone+brightness*lerp(.42,1,scan), saturate(hold+band*hold*.14));
            }
            ENDCG
        }
    }
}