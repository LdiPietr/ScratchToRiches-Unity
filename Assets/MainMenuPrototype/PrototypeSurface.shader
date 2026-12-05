Shader "Scratchaholic/Prototype CRT Surface"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Mode ("Surface mode", Float) = 0
        _SurfaceDetail ("Surface detail", Range(0,1)) = .65
        [Toggle] _ZWrite ("Write depth", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite [_ZWrite]
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _Mode, _SurfaceDetail;
            float _ScratchIntroActive;
            float4 _ScratchIntroLighting, _ScratchIntroLamp, _ScratchIntroTarget, _ScratchIntroFx, _ScratchIntroBeam;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; };
            v2f vert(appdata v) {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.normal=UnityObjectToWorldNormal(v.normal); return o;
            }
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            fixed4 frag(v2f i):SV_Target {
                float2 uv=i.uv; float2 p=uv-.5;
                float4 lighting = _ScratchIntroActive > .5 ? _ScratchIntroLighting : float4(1,1.35,.60,.95);
                float4 lampData = _ScratchIntroActive > .5 ? _ScratchIntroLamp : float4(-2.3,5.9,-2.5,.028);
                float4 targetData = _ScratchIntroActive > .5 ? _ScratchIntroTarget : float4(-.55,1.85,-.32,.920505);
                float4 fx = _ScratchIntroActive > .5 ? _ScratchIntroFx : float4(0,1,1,1);
                float softness = _ScratchIntroActive > .5 ? max(.005,_ScratchIntroBeam.x) : .095;
                float fill = _ScratchIntroActive > .5 ? _ScratchIntroBeam.y : .09;
                float feather = _ScratchIntroActive > .5 ? max(.5,_ScratchIntroBeam.z) : 2.4;
                // A narrow initial cone retains its direction; softness increases as it opens.
                softness *= lerp(.24,1,saturate((1-targetData.w)/.105));
                float3 l=normalize(lampData.xyz-i.world);
                float3 lampAxis=normalize(targetData.xyz-lampData.xyz);
                float cone=smoothstep(targetData.w-softness,targetData.w+softness*.35,dot(-l,lampAxis));
                if(_Mode<.5) {
                    float3 n=normalize(i.normal);
                    float3 v=normalize(_WorldSpaceCameraPos-i.world);
                    float ndl=saturate(dot(n,l));
                    float wrapped=saturate((dot(n,l)+.35)/1.35);
                    float lit=lampData.w+cone*(ndl+fill*wrapped)*lighting.y;
                    lit+=fill*cone*.35;
                    float spec=pow(saturate(dot(n,normalize(l+v))),32)*cone*.105*lighting.y;
                    float rim=pow(1-saturate(dot(n,v)),3)*cone*.026;
                    float grain=(noise(i.world.xy*170+i.world.z*39)-.5)*.085*_SurfaceDetail;
                    return fixed4(max(0,_Color.rgb*(lit+grain)+float3(1,.87,.67)*(spec+rim))*lighting.x,1);
                }
                if(_Mode<1.5) {
                    float reflection=exp(-pow((uv.x-.26)*4.0,2)-pow((uv.y-.78)*5.8,2))*.073;
                    float edge=pow(saturate(length(p)*1.6),3);
                    float sheen=exp(-pow((uv.x+.22*uv.y-.42)*8,2))*exp(-pow((uv.y-.78)*3,2))*.018;
                    return fixed4((_Color.rgb*(1-edge*.5)*(lampData.w+cone*.85)+(reflection+sheen)*lighting.y*cone)*lighting.x,1);
                }
                if(_Mode<2.5) {
                    float vignette=saturate(1-1.6*dot(p,p));
                    float grain=hash(floor(uv*float2(512,384)))*.012;
                    float staticNoise=hash(floor(uv*float2(384,220))+floor(_Time.y*28))*.13;
                    float unstable=(1-smoothstep(.15,.82,fx.y))*smoothstep(.015,.13,fx.y);
                    grain+=staticNoise*unstable;
                    float sweep=exp(-pow((uv.y-frac(_Time.y*.7))*26,2))*.055*unstable;
                    grain+=sweep;
                    float reflection=exp(-pow((uv.x-.26)*4.0,2)-pow((uv.y-.78)*5.8,2))*.073;
                    float3 off=(float3(.023,.035,.034)*(lampData.w+cone*.85)+reflection*lighting.y*cone)*lighting.x;
                    return fixed4(lerp(off,_Color.rgb*vignette+grain,fx.y),1);
                }
                if(_Mode<3.5) return fixed4(_Color.rgb*lighting.x*(lampData.w+cone*.85),_Color.a);
                if(_Mode<4.5) {
                    float a=step(.73,frac(uv.y*128))*.19;
                    clip(a-.01); return fixed4(0,0,0,a);
                }
                if(_Mode<5.5) {
                    float edge=pow(saturate(1-4*dot(p,p)),3.0);
                    // Continuous object-space variation: never hash a per-pixel world grid.
                    float seed=sin(unity_ObjectToWorld._m03*1.7+unity_ObjectToWorld._m23*2.9)*.5+.5;
                    float2 flow=uv+float2(fx.x*.009,-fx.x*.095);
                    float curl=noise(float2(flow.y*3.4,fx.x*.08+seed*3))*1.5-.75;
                    flow.x+=curl*.30;
                    float2 warp=float2(noise(flow*3.8+17),noise(flow*4.5-9))-.5;
                    float n=noise(flow*float2(5.8,2.4)+warp*2.7)*.67+noise(flow*float2(13,6)+warp*3)*.33;
                    float filaments=pow(saturate(1-abs(n-.55)*4.2),4);
                    float mist=smoothstep(.36,.88,n)*.09;
                    float a=saturate(edge*(filaments*.135+mist)*lighting.x*lighting.z*(.12+cone*.88));
                    return fixed4(_Color.rgb,a);
                }
                if(_Mode<6.5) {
                    // Wide Gaussian haze rather than a hard triangular silhouette.
                    float width=lerp(.38,.095,uv.y);
                    float radial=abs(p.x)/max(.025,width);
                    float soft=exp(-radial*radial*feather);
                    float edgeFade=pow(saturate(1-4*p.x*p.x),2);
                    float longitudinal=smoothstep(0,.48,uv.y)*(1-smoothstep(.65,1,uv.y));
                    float rays=lerp(.78,1,noise(float2(p.x*7,uv.y*3-fx.x*.022)));
                    float a=saturate(soft*edgeFade*longitudinal*rays*.17*lighting.x*lighting.w);
                    return fixed4(_Color.rgb,a);
                }
                if(_Mode<7.5) {
                    float expand=smoothstep(.17,.90,fx.y);
                    float thickness=lerp(.006,.45,expand);
                    float core=exp(-pow(p.y/max(.004,thickness),2)*3.2);
                    float halo=exp(-abs(p.y)/max(.009,thickness*2.6))*.30;
                    float xMask=smoothstep(.5,.46,abs(p.x));
                    float a=saturate((core+halo)*fx.z*xMask);
                    clip(a-.002); return fixed4(lerp(float3(.82,.96,1),_Color.rgb,expand),a);
                }
                return fixed4(lerp(float3(.17,.12,.045),_Color.rgb,fx.w)*lighting.x,1);
            }
            ENDCG
        }
    }
}