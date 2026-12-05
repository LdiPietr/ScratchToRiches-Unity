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
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _Mode, _SurfaceDetail;
            float _ScratchIntroActive;
            float4 _ScratchIntroLighting, _ScratchIntroLamp, _ScratchIntroTarget, _ScratchIntroFx, _ScratchIntroBeam;
            float4 _ScratchIntroAtmosphere, _ScratchIntroVolume, _ScratchIntroCRT, _ScratchIntroCinema;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; };
            v2f vert(appdata v) {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.normal=UnityObjectToWorldNormal(v.normal); return o;
            }
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            float volumeScatter(float3 p, float4 lamp, float4 target, float softness, float feather, float turbulence, float clock)
            {
                float3 d=p-lamp.xyz;
                float dist=max(.01,length(d));
                float3 axis=normalize(target.xyz-lamp.xyz);
                float forward=dot(d/dist,axis);
                float longitudinal=smoothstep(.04,.40,dot(d,axis))*(1-smoothstep(5.2,8.0,dot(d,axis)));
                float cone=smoothstep(target.w-softness,target.w+softness*.6,forward);
                float core=pow(saturate(cone),max(.5,feather*.65));
                float density=noise(p.xy*.8+p.z*.47+float2(clock*.013,-clock*.032));
                float detail=noise(p.xy*2.7-p.z*.8+float2(-clock*.024,clock*.019));
                return core*longitudinal*lerp(1, .50+.65*density+.25*detail,turbulence)/(1+.055*dist*dist);
            }
            float dustMotes(float2 p, float clock)
            {
                float2 grid=p*18.0+float2(clock*.04,-clock*.12);
                float2 cell=floor(grid);
                float h=hash(cell+17.1);
                float2 center=.18+.64*float2(hash(cell+4.2),hash(cell+8.9));
                center+=float2(sin(clock*.32+h*12),cos(clock*.24+h*8))*.075;
                float size=lerp(.035,.075,hash(cell+31.7));
                float d=length(frac(grid)-center);
                float footprint=max(length(ddx(grid)),length(ddy(grid)));
                float blur=max(size*.65,footprint*.5);
                float dotMask=1-smoothstep(size,size+blur,d);
                float coverage=saturate(size*size/max(size*size,blur*blur));
                return dotMask*coverage*step(.87,h)*lerp(.4,1,hash(cell+1.6));
            }
            fixed4 frag(v2f i):SV_Target {
                float2 uv=i.uv; float2 p=uv-.5;
                if(_Mode>9.5) {
                    float4 cinema=_ScratchIntroCinema;
                    float v=smoothstep(.23,.72,length(p*float2(1.0,1.05)))*cinema.x;
                    float grain=(hash(floor(i.pos.xy*.7)+floor(cinema.w*24.0)*float2(11.0,17.0))-.5)*cinema.y;
                    float a=saturate(v+abs(grain))*cinema.z;
                    float tone=grain>0 && v<.008 ? .32 : 0;
                    return fixed4(tone,tone,tone,a);
                }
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
                    float4 crt=_ScratchIntroActive>.5 ? _ScratchIntroCRT : float4(.065,.16,0,0);
                    float vignette=saturate(1-1.6*dot(p,p));
                    float grain=hash(floor(uv*float2(512,384)))*.012;
                    float staticNoise=hash(floor(uv*float2(384,220))+floor(crt.z*28))*.13;
                    float unstable=(1-smoothstep(.15,.82,fx.y))*smoothstep(.015,.13,fx.y);
                    grain+=staticNoise*unstable;
                    float sweep=exp(-pow((uv.y-frac(crt.z*.7))*26,2))*.055*unstable;
                    grain+=sweep;
                    grain+=sin(crt.z*53.0+uv.y*8.0)*crt.x*.12*unstable;
                    float reflection=exp(-pow((uv.x-.26)*4.0,2)-pow((uv.y-.78)*5.8,2))*.073;
                    float3 off=(float3(.023,.035,.034)*(lampData.w+cone*.85)+reflection*lighting.y*cone)*lighting.x;
                    float lockOn=1-crt.x*unstable*(.5+.5*sin(crt.z*41.0));
                    return fixed4(lerp(off,(_Color.rgb*vignette+grain)*lockOn,fx.y),1);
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
                    float2 flow=uv+float2(fx.x*.013,-fx.x*.085);
                    float curl=noise(float2(flow.y*3.4,fx.x*.08+seed*3))*1.5-.75;
                    flow.x+=curl*.42;
                    float2 warp=float2(noise(flow*3.8+17),noise(flow*4.5-9))-.5;
                    float n=noise(flow*float2(5.8,2.4)+warp*2.7)*.67+noise(flow*float2(13,6)+warp*3)*.33;
                    float filamentWidth=lerp(4.0,5.4,noise(flow*2.0+seed));
                    float filaments=pow(saturate(1-abs(n-.55)*filamentWidth),4.4);
                    float ribbon=exp(-pow((flow.x-.5-.22*sin(flow.y*5.0+seed*8.0))*4.2,2));
                    float fine=noise(flow*float2(9.0,3.8)+warp*3.1);
                    float strata=pow(saturate(1-abs(fine-.51)*5.5),4.0);
                    float mist=smoothstep(.36,.88,n)*.035;
                    float a=saturate(edge*(filaments*.105+strata*ribbon*.105+mist)*lighting.x*lighting.z*(.07+cone*.93));
                    return fixed4(_Color.rgb,a);
                }
                if((_Mode>5.5 && _Mode<6.5) || _Mode>8.5) {
                    // Integrate light scattering in two disjoint world-space slabs.
                    // Scene depth testing occludes the rear slab behind the cabinet.
                    float4 atmosphere=_ScratchIntroActive>.5 ? _ScratchIntroAtmosphere : float4(.38,.52,.24,.35);
                    float4 depths=_ScratchIntroActive>.5 ? _ScratchIntroVolume : float4(-5.8,-1.45,.85,0);
                    float nearZ=_Mode>8.5 ? depths.x : depths.y;
                    float farZ=_Mode>8.5 ? depths.y : depths.z;
                    float3 camera=_WorldSpaceCameraPos;
                    float3 ray=i.world-camera;
                    if(ray.z<=.001 || camera.z>=farZ) return fixed4(0,0,0,0);
                    nearZ=max(nearZ,camera.z+.03);
                    if(farZ<=nearZ) return fixed4(0,0,0,0);
                    float dz=(farZ-nearZ)/12.0;
                    float sum=0;
                    float veil=0;
                    [loop] for(int j=0;j<12;j++) {
                        float z=nearZ+(j+.5)*dz;
                        float3 samplePos=camera+ray*((z-camera.z)/ray.z);
                        float scatter=volumeScatter(samplePos,lampData,targetData,softness,feather,atmosphere.w,fx.x);
                        sum+=scatter*dz;
                        float3 offset=(samplePos-float3(-.2,3.1,-.5))*float3(.22,.26,.30);
                        float falloff=exp(-dot(offset,offset)*2.1);
                        veil+=falloff*(.48+.52*noise(samplePos.xy*.65+samplePos.z*.4+fx.x*.013))*dz;
                    }
                    float3 dustPos=camera+ray*((lerp(nearZ,farZ,.36)-camera.z)/ray.z);
                    float3 dustPos2=camera+ray*((lerp(nearZ,farZ,.75)-camera.z)/ray.z);
                    float dustLight=volumeScatter(dustPos,lampData,targetData,softness,feather,atmosphere.w,fx.x);
                    float dustLight2=volumeScatter(dustPos2,lampData,targetData,softness,feather,atmosphere.w,fx.x);
                    float dust=(dustMotes(dustPos.xy+dustPos.z*.37,fx.x*atmosphere.z)*dustLight+
                        dustMotes(dustPos2.xy+dustPos2.z*.37+float2(7.23,2.71),fx.x*atmosphere.z*.8)*dustLight2)*atmosphere.y*.63;
                    float boundsFade=smoothstep(0,.15,uv.x)*smoothstep(0,.15,1-uv.x)*smoothstep(0,.15,uv.y)*smoothstep(0,.15,1-uv.y);
                    float shaft=sum*.095*lighting.w;
                    float haze=veil*.022*atmosphere.x;
                    float a=saturate((shaft+haze+dust)*lighting.x*boundsFade);
                    return fixed4(_Color.rgb,a);
                }
                if(_Mode<7.5) {
                    float expand=smoothstep(.17,.90,fx.y);
                    float thickness=lerp(.0025,.45,expand);
                    float core=exp(-pow(p.y/max(.0025,thickness),2)*3.2);
                    float halo=exp(-abs(p.y)/max(.005,thickness*2.6))*.21;
                    float xMask=1-smoothstep(.46,.5,abs(p.x));
                    float a=saturate((core+halo)*fx.z*xMask);
                    clip(a-.002); return fixed4(lerp(float3(.82,.96,1),_Color.rgb,expand),a);
                }
                return fixed4(lerp(float3(.17,.12,.045),_Color.rgb,fx.w)*lighting.x,1);
            }
            ENDCG
        }
    }
}