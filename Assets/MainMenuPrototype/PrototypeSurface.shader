Shader "Scratchaholic/Prototype CRT Surface"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Mode ("Surface mode", Float) = 0
        _SurfaceDetail ("Surface detail", Range(0,1)) = .65
        [Toggle] _ZWrite ("Write depth", Float) = 1
        _PropContact ("Prop contact layout", Vector) = (0,0,0,0)
        _CRTBrandTex ("CRT phosphor source", 2D) = "black" {}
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
            float _ScratchIntroBrandOpacity;
            sampler2D _CRTBrandTex;
            float4 _CRTBrandTex_TexelSize;
            float4 _PropContact;
            float _ScratchIntroActive, _ScratchIntroHandoff, _ScratchIntroPhosphorMatch;
            float _ScratchIntroChannelBand;
            float4 _ScratchIntroSignalColor;
            float4 _ScratchIntroLighting, _ScratchIntroLamp, _ScratchIntroTarget, _ScratchIntroFx, _ScratchIntroBeam;
            float4 _ScratchIntroStandbyLens;
            float4 _ScratchIntroAtmosphere, _ScratchIntroVolume, _ScratchIntroCRT, _ScratchIntroCinema, _ScratchIntroAir;
            float4 _ScratchIntroAtmospherePolish, _ScratchIntroScreenRegion;
            float4 _ScratchIntroSmokeSource, _ScratchIntroPlume, _ScratchIntroRoomSmoke, _ScratchIntroNoir;
            float4 _ScratchIntroChiaroscuro;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; };
            v2f vert(appdata v) {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.normal=UnityObjectToWorldNormal(v.normal); return o;
            }
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            // Same practical fixture for solid surfaces, dust and smoke. Penumbra is in
            // angular space, not a directional overlay pasted across the shot.
            float practicalMask(float cosine, float cutoff, float edge)
            {
                return smoothstep(cutoff-edge,cutoff+edge*.72,cosine);
            }
            float practicalGain(float distanceSquared)
            {
                return 1.65/(1+.038*distanceSquared);
            }
            float floorRebound(float2 worldXZ, float3 lamp, float3 aim)
            {
                // Pinned to the actual fixture. Broad spill follows its small pendulum arc.
                float2 hit=lerp(lamp.xz,aim.xz,(lamp.y-.50)/max(.25,lamp.y-aim.y));
                float2 delta=(worldXZ-hit+float2(.20,1.08))/float2(3.35,2.25);
                return exp(-dot(delta,delta)*1.24);
            }
            float practicalVisibility(float3 sampleWorld, float3 lamp)
            {
                // Approximate the authored opaque cabinet and table in the volume integration.
                // This stops the beam shining through either object, with a soft transition at their edges.
                float3 d=sampleWorld-lamp;
                float tvT=(-.905-lamp.z)/max(.001,d.z);
                float2 hitTV=(lamp+d*tvT).xy;
                float cabinet=(1-smoothstep(1.98,2.13,abs(hitTV.x)))
                    *smoothstep(.48,.60,hitTV.y)*(1-smoothstep(3.21,3.37,hitTV.y));
                float underTV=smoothstep(-.905,-.75,sampleWorld.z)*cabinet*step(.01,d.z)*step(tvT,1);
                float tableT=(lamp.y-.50)/max(.001,-d.y);
                float2 hitTable=(lamp+d*tableT).xz;
                float table=(1-smoothstep(2.51,2.69,abs(hitTable.x)))
                    *(1-smoothstep(1.37,1.53,abs(hitTable.y-.015)));
                float underTable=(1-smoothstep(.34,.50,sampleWorld.y))*table*step(.01,-d.y)*step(tableT,1);
                return (1-.92*underTV)*(1-.91*underTable);
            }
            float volumeScatter(float3 p, float4 lamp, float4 target, float softness, float feather, float turbulence, float irregularity, float clock)
            {
                float3 d=p-lamp.xyz;
                float dist=max(.01,length(d));
                float3 axis=normalize(target.xyz-lamp.xyz);
                float forward=dot(d/dist,axis);
                float axial=dot(d,axis);
                float longitudinal=smoothstep(.007,.16,axial)*(1-smoothstep(5.40,7.40,axial));
                float density=noise(p.xy*.8+p.z*.47+float2(clock*.013,-clock*.032));
                float detail=noise(p.xy*2.7-p.z*.8+float2(-clock*.024,clock*.019));
                float opticalEdge=clamp(softness*.29,.016,.029);
                float scatter=practicalMask(forward,target.w+(density-.5)*opticalEdge*.18*irregularity,opticalEdge);
                // Close to the fixture the diffuser is a disc, not a point source.
                // Blend the near field continuously into the distant angular cone.
                float radial=length(d-axis*axial);
                float aperture=.204+max(axial,0)*.20;
                float diffuser=1-smoothstep(aperture*.52,aperture,radial);
                float nearField=smoothstep(.004,.045,axial)*(1-smoothstep(.24,.62,axial));
                scatter=max(scatter,diffuser*nearField*.86);
                float pockets=.65+.61*density+.14*detail;
                return scatter*longitudinal*lerp(1,pockets,turbulence*.67)*practicalGain(dist*dist)*practicalVisibility(p,lamp.xyz);
            }
            // The same analytic plume is used for the near-source ribbon and dispersed room smoke.
            float3 plumeCentre(float height, float clock, float2 current, float4 plume)
            {
                float age=height/max(.05,plume.x);
                float t=clock-age;
                float curlRamp=1-exp(-height*1.35);
                float lift = smoothstep(.10,.74,height);
                float carry=age*(.43+.57*lift);
                // The draft gathers with height and travels with the puff's birth time.
                // A fixed source means the first wisps lift instead of sliding on the bowl.
                float gust=sin(t*.94+.22)+.38*sin(t*1.85+1.6)+.22*sin(t*2.8-height*.74);
                float curl=.60*sin(t*.72+height*1.4)+.25*sin(t*1.31-height*2.4)
                    +.10*sin(t*2.21-height*4.3);
                return float3((current.x+.056*lift*gust)*carry+plume.y*curlRamp*curl,
                    height, (current.y+.021*lift*sin(t*1.17+.4))*carry+.082*curlRamp*sin(t*.58+height*1.8));
            }
            float sourceSmoke(float3 p, float clock, float2 current, float4 source, float4 plume)
            {
                float3 q=p-source.xyz;
                float h=q.y;
                if(h<0 || h>5.5) return 0;
                float3 c=plumeCentre(h,clock,current,plume);
                float age=h/max(.05,plume.x);
                float birth=clock-age;
                float split=smoothstep(.17,.79,h);
                float dissolve=smoothstep(.25,1.33,h);
                float2 warp=float2(noise(float2(birth*.94,h*5.2)),noise(float2(birth*.68+13,h*5.8)))-.5;
                float width=.013+plume.z*h*.205;
                float2 radial=(q.xz-c.xz)/max(.016,width)-warp*.67*split;
                float twist=birth*1.18+h*4.35+.48*sin(birth*.69);
                float2 side=float2(cos(twist),sin(twist))*split;
                float2 a=radial-side*.28;
                float2 b=radial+side*1.02;
                float2 d=radial+float2(-side.y,side.x)*1.20;
                float compression=lerp(2.0,4.0,split);
                float main=exp(-dot(a,a)*compression);
                float second=exp(-dot(b,b)*compression*1.1);
                float fine=exp(-dot(d,d)*compression*1.64);
                // Advect separate packets of density; the base is steady but the higher strands
                // break, overtake each other and briefly leave gaps in the lit part of the plume.
                float packet=noise(float2(birth*1.25+3.1,h*4.8));
                float gate=smoothstep(.28,.65,packet);
                float offsetGate=smoothstep(.24,.70,noise(float2(birth*.95-13.4,h*4.1)));
                float coreGain=lerp(1,lerp(.30,.90,gate),dissolve);
                float fringe=exp(-dot(radial,radial)*.66)*dissolve*lerp(.027,.11,offsetGate);
                float fineStrands = second*lerp(.12,.57,offsetGate)+fine*.26*gate;
                float density=main*coreGain*lerp(1,.70,split)+split*fineStrands+fringe;
                return density*smoothstep(.008,.058,h)*(1-smoothstep(2.45,4.85,h));
            }
            float upperSmoke(float3 p, float clock, float2 current)
            {
                float4 source=_ScratchIntroSmokeSource;
                float4 plume=_ScratchIntroPlume;
                float h=p.y-source.y;
                float3 q=p-source.xyz;
                float3 c=plumeCentre(max(0,h),clock,current,plume);
                float width=.10+plume.z*max(0,h)*1.45;
                float2 radial=(q.xz-c.xz)/max(.1,width);
                float dispersed=exp(-dot(radial,radial)*.85);
                float n=noise(float2(q.x*1.5+q.z*.9,h*1.4-clock*plume.x));
                return dispersed*(.25+.75*n)*smoothstep(.40,1.4,h)*(1-smoothstep(3.9,5.5,h))*source.w;
            }
            // Old smoke already suspended throughout the room, not emitted by the television.
            // Slowly advected, anisotropic layers: soft billows, broad foreground clouds and ceiling accumulation.
            float roomSmoke(float3 p, float clock, float upperAmount)
            {
                float2 q=p.xz*float2(.21,.17)+float2(-clock*.026,clock*.014);
                float bend=noise(q+float2(8.7,3.2));
                float a=noise(float2(q.x+p.y*.23+bend*.7,q.y+p.y*.39));
                float bendY=noise(float2(p.x*.32+p.z*.21-clock*.023,p.y*.44+clock*.014));
                float b=noise(float2(p.x*.42+p.z*.13-clock*.035+ bend*.55,p.y*.82+p.z*.15+clock*.018+bendY*.75));
                float folds=noise(float2(p.x*.87+p.z*.31-clock*.027,p.y*1.65+p.z*.22+bendY*1.3));
                float billow=smoothstep(.30,.78,a*.49+b*.37+folds*.14);
                float heightMask=smoothstep(.35,1.7,p.y)*(1-smoothstep(6.7,9.5,p.y));
                float upper=smoothstep(2.5,4.7,p.y)*(1-smoothstep(7.5,9.5,p.y));
                float roomEdge=exp(-pow(p.x*.082,2));
                float nearCloud=1-smoothstep(-8.5,-1.5,p.z);
                return roomEdge*(.055+.42*billow+.30*nearCloud*billow+.37*upper*upperAmount*(.22+.78*a))*heightMask;
            }
            float dustMotes(float2 p, float clock, float sizeScale, float population)
            {
                float2 grid=p*18.0+float2(clock*.04,-clock*.12);
                float2 cell=floor(grid);
                float h=hash(cell+17.1);
                float2 center=.18+.64*float2(hash(cell+4.2),hash(cell+8.9));
                center+=float2(sin(clock*.32+h*12),cos(clock*.24+h*8))*.075;
                float size=lerp(.024,.082,pow(hash(cell+31.7),1.6))*sizeScale;
                float d=length(frac(grid)-center);
                float footprint=max(length(ddx(grid)),length(ddy(grid)));
                float blur=max(size*.65,footprint*.5);
                float dotMask=1-smoothstep(size,size+blur,d);
                float coverage=saturate(size*size/max(size*size,blur*blur));
                return dotMask*coverage*step(1-saturate(population),h)*lerp(.20,1,pow(hash(cell+1.6),1.65));
            }
            // Soft, view-dependent reflection on the existing curved glass. Keep all energy
            // inside the lamp pool so this cannot reveal the set before the light comes up.
            float glassReflection(float3 world, float3 normal, float3 lampDir, float cone)
            {
                float3 view = normalize(_WorldSpaceCameraPos-world);
                float3 n = normalize(normal);
                n *= dot(n,view)<0 ? -1 : 1;
                float alignment = saturate(dot(n,normalize(lampDir+view)));
                float sky = pow(saturate(1-dot(n,view)),2.0)*.042;
                float3 reflected=reflect(-view,n);
                float oval=exp(-pow((reflected.x-lampDir.x)*3.2,2)-pow((reflected.y-lampDir.y)*3.8,2));
                float shoulder=pow(saturate(1-dot(n,view)),2.0)*.058;
                                float crescent=exp(-pow((reflected.y-lampDir.y)*13.0,2.0))*
                    exp(-pow((reflected.x-lampDir.x)*3.1,2.0));
                return (pow(alignment,24)*.063+pow(alignment,80)*.066+oval*.031+crescent*.039+sky+shoulder)*cone;
            }

            float coalBreath(float clock)
            {
                return .76+.13*sin(clock*2.7+.3)+.09*sin(clock*5.9+1.7);
            }

            // Recover only the light-producing strokes from the branding artwork.
            // Dark outlines and shadows have no separate opacity on the tube.
            float3 brandPhosphor(float2 q)
            {
                float2 edge=min(q,1-q);
                if (min(edge.x,edge.y)<=0) return 0;
                float2 dx=float2(_CRTBrandTex_TexelSize.x,0)*1.25;
                float2 dy=float2(0,_CRTBrandTex_TexelSize.y)*.86;
                float4 rgba=tex2D(_CRTBrandTex,q);
                float3 nearby=(tex2D(_CRTBrandTex,q+dx).rgb+tex2D(_CRTBrandTex,q-dx).rgb+
                    tex2D(_CRTBrandTex,q+dy).rgb+tex2D(_CRTBrandTex,q-dy).rgb)*.25;
                float3 signal=rgba.rgb*rgba.a;
                float ink=smoothstep(.10,.83,dot(signal,float3(.299,.587,.114)));
                float fringe=smoothstep(.19,.89,dot(nearby,float3(.299,.587,.114)))*rgba.a;
                float warm=smoothstep(.13,.41,signal.r-signal.g)*(1-ink);
                return float3(.77,.675,.462)*ink+float3(.37,.155,.066)*warm*
                    smoothstep(.18,.47,signal.r)+float3(.12,.068,.024)*fringe;
            }

            fixed4 frag(v2f i):SV_Target {
                float2 uv=i.uv; float2 p=uv-.5;
                if(_Mode>11.5 && _Mode<12.5) {
                    float glow=_ScratchIntroLighting.x*_ScratchIntroVolume.w;
                    float flicker=.88+.12*sin(_ScratchIntroFx.x*3.4);
                    return fixed4(_Color.rgb*glow*flicker,1);
                }
                if(_Mode>10.5 && _Mode<11.5) {
                    float4 source=_ScratchIntroSmokeSource;
                    float4 plume=_ScratchIntroPlume;
                    float4 air=_ScratchIntroAir;
                    // Evaluate the wisp at its moving world depth, not the nearer proxy depth.
                    // Otherwise the base appears to slide sideways off the ember on the approach.
                    float3 eye=_WorldSpaceCameraPos;
                    float3 ray=i.world-eye;
                    float drift=air.y/max(.05,plume.x);
                    float plane=source.z+(eye.y-source.y)*drift-eye.z;
                    float3 p3=eye+ray*(plane/max(.001,ray.z-ray.y*drift));
                    float h=p3.y-source.y;
                    // Integrate a short depth interval instead of treating the plume as
                    // a ribbon stuck to a single plane in front of the glass.
                    float thickness=(.019+max(0,h)*plume.z*.20)*smoothstep(.0,.13,h);
                    float3 sampleRay=ray/max(.001,ray.z-ray.y*drift);
                    float3 stepRay=sampleRay*thickness;
                    float clock=_ScratchIntroFx.x;
                    float nearSmoke=sourceSmoke(p3,clock,air.xy,source,plume)*.38;
                    nearSmoke+=(sourceSmoke(p3-stepRay,clock,air.xy,source,plume)+
                                sourceSmoke(p3+stepRay,clock,air.xy,source,plume))*.24;
                    nearSmoke+=(sourceSmoke(p3-2*stepRay,clock,air.xy,source,plume)+
                                sourceSmoke(p3+2*stepRay,clock,air.xy,source,plume))*.07;
                    float light=_ScratchIntroLighting.x;
                    float cone=volumeScatter(p3,_ScratchIntroLamp,_ScratchIntroTarget,max(.005,_ScratchIntroBeam.x),max(.5,_ScratchIntroBeam.z),_ScratchIntroAtmosphere.w,air.z,_ScratchIntroFx.x);
                    float edge=smoothstep(0,.08,uv.x)*smoothstep(0,.08,1-uv.x)*smoothstep(0,.08,1-uv.y);
                    // Only the lamp gives the upper layers enough contrast to resolve.
                    float powered=lerp(1,.22,smoothstep(.12,.90,_ScratchIntroFx.y));
                    float rootLight=lerp(.105,.014,smoothstep(.12,.70,h));
                    rootLight+=.10*coalBreath(clock)*(1-smoothstep(.03,.24,h));
                    float a=nearSmoke*source.w*plume.w*light*(rootLight+cone*1.27)*powered*(1-smoothstep(1.68,2.58,h))*edge;
                    float3 wisps=lerp(float3(.50,.50,.49),float3(.73,.68,.61),saturate(cone*1.22));
                    wisps=lerp(wisps,float3(.60,.34,.19),.20*(1-smoothstep(.04,.21,h)));
                    return fixed4(lerp(wisps,wisps*_ScratchIntroNoir.rgb,.26),saturate(a/(1+.96*a)));
                }
                if(_Mode>9.5 && _Mode<10.5) {
                    float4 cinema=_ScratchIntroCinema;
                    // 35 mm print texture: two scales of grain refreshed at 24 fps,
                    // quiet print falloff and a few soft dust flecks. No scanlines.
                    float frame=fmod(floor(cinema.w*24.0),4096.0);
                    float2 seed=frame*float2(11.0,17.0);
                    float2 sampleAt=uv*float2(1450.0,819.0);
                    float fine=hash(floor(sampleAt)+seed);
                    float stock=noise(sampleAt*.41-seed*.77);
                    float clustering = noise(sampleAt*.087+seed*.13);
                    float grain=(.56*fine+.44*stock-.5)*2.0;
                    float edge=smoothstep(.30,.75,length(p*float2(1.04,1.06)));
                    float strength=cinema.y*(1-.88*edge)*lerp(.67,1.18,clustering);
                    float grainOpacity=abs(grain)*strength;
                    float2 dustAt=uv*float2(125.0,71.0)+seed*.21;
                    float dustCell=hash(floor(dustAt)+seed.yx);
                    float dust=step(.9988,dustCell)*(1-smoothstep(.035,.13,length((frac(dustAt)-.5)*float2(1.5,.75))));
                    // Rare, short emulsion abrasion near the margin; never a recurring scanline.
                    float reel=floor(frame*.19);
                    float abrasionX=lerp(.045,.15,hash(float2(reel,11.0)));
                    float abrasionY=hash(float2(4.0,reel));
                    float abrasion=step(.975,hash(float2(reel,27.0)))*
                        (1-smoothstep(.00022,.00074,abs(uv.x-abrasionX+(uv.y-.5)*.004)))*
                        (1-smoothstep(.018,.083,abs(uv.y-abrasionY)));
                    float vignette=edge*cinema.x;
                    float opacityFilm=saturate(vignette+grainOpacity+dust*.062+abrasion*.26)*cinema.z;
                    float3 printWhite=float3(.225,.216,.20);
                    float3 flecks=printWhite*(max(0,grain)*strength*.76+dust*.039+abrasion*.14);
                    float3 printShadow=float3(.005,.005,.006)*vignette;
                    float fade=saturate(_ScratchIntroHandoff);
                    float bandT=saturate(_ScratchIntroChannelBand);
                    float bandPhase=sin(bandT*3.14159265);
                    float bandY=lerp(1.11,-.10,bandT);
                    float dy=uv.y-bandY;
                    // One soft, narrow tracking band; no full-frame white or black flash.
                    float band=(exp(-abs(dy)*54)*.27+exp(-abs(dy+.018)*26)*.105)*bandPhase;
                    band*=.76+.24*noise(float2(uv.x*98,frame*4.1));
                    float opacity=band+(fade+opacityFilm*(1-fade))*(1-band);
                    float3 film=(printShadow+flecks)*cinema.z*(1-fade);
                    float3 signal=_ScratchIntroSignalColor.rgb*fade;
                    float3 color=((film+signal)*(1-band)+float3(.65,.73,.60)*band)/max(opacity,.0001);
                    return fixed4(color,opacity);
                }
                float4 lighting = _ScratchIntroActive > .5 ? _ScratchIntroLighting : float4(1,1.35,.82,.78);
                float4 contrast = _ScratchIntroActive > .5 ? _ScratchIntroChiaroscuro : float4(1.35,.55,.095,.26);
                float4 noir = _ScratchIntroActive > .5 ? _ScratchIntroNoir : float4(1,.85,.67,.065);
                float4 lampData = _ScratchIntroActive > .5 ? _ScratchIntroLamp : float4(-.37,5.65,-2.05,.022);
                float4 targetData = _ScratchIntroActive > .5 ? _ScratchIntroTarget : float4(-.37,2.03,-.975,.91706);
                float4 fx = _ScratchIntroActive > .5 ? _ScratchIntroFx : float4(0,1,1,1);
                float softness = _ScratchIntroActive > .5 ? max(.005,_ScratchIntroBeam.x) : .095;
                float fill = _ScratchIntroActive > .5 ? _ScratchIntroBeam.y : .09;
                float feather = _ScratchIntroActive > .5 ? max(.5,_ScratchIntroBeam.z) : 2.4;
                // A narrow initial cone retains its direction; softness increases as it opens.

                float3 l=normalize(lampData.xyz-i.world);
                float3 lampAxis=normalize(targetData.xyz-lampData.xyz);
                float3 fromLamp=i.world-lampData.xyz;
                float cone=practicalMask(dot(-l,lampAxis),targetData.w,clamp(softness*.29,.016,.029))
                    *practicalGain(dot(fromLamp,fromLamp))*practicalVisibility(i.world,lampData.xyz);
                if(_Mode>=30.5 && _Mode<31.5)
                {
                    float3 normal=normalize(i.normal);
                    float band=1-smoothstep(.04,.55,abs(normal.y));
                    float patina=.86+.19*noise(i.world.xz*43+i.world.xy*.25);
                    float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                    float rolledEdge=pow(1-saturate(abs(dot(eye,normal))),3)*band;
                    // Near the opening, the painted metal picks up warm spill from the diffuser.
                    // Keep the cable and upper shell subdued.
                    float aperture=1-smoothstep(.03,.24,abs(i.world.y-lampData.y));
                    float underRim=saturate(-normal.y);
                    float3 enamel=_Color.rgb*patina*(.13+.16*band+.08*underRim);
                    float axial=dot(i.world-lampData.xyz,lampAxis);
                    float reveal=exp(-pow((axial+.018)*25,2));
                    float lowerLip=reveal*lerp(.42,1,saturate(underRim+rolledEdge*.7));
                    enamel+=float3(.105,.058,.022)*(rolledEdge*.40+aperture*(.18+.82*underRim));
                    enamel+=float3(.29,.145,.05)*lowerLip;
                    return fixed4(enamel*lighting.x,1);
                }
                if(_Mode>=31.5 && _Mode<32.5)
                {
                    float center=1-smoothstep(.08,.51,length(p));
                    return fixed4(_Color.rgb*lighting.x*(.47+.45*center),1);
                }
                if(_Mode>=32.5 && _Mode<34.5) {
                    // Low-level light for architecture only. No added shaft across the set.
                    float2 xy=i.world.xy;
                    float2 door=(xy-float2(-4.5,1.22))*float2(.26,.26);
                    float2 window=(xy-float2(5.28,3.73))*float2(.25,.36);
                    float doorway=exp(-dot(door,door))*smoothstep(-1.38,-.72,xy.y);
                    float coolWall=exp(-dot(window,window))*smoothstep(1.3,3.0,i.world.z);
                    float returns=smoothstep(6.7,8.0,abs(i.world.x))*smoothstep(-14.0,2.5,i.world.z);
                    float contact=smoothstep(-1.35,-.73,i.world.y);
                    float grain=.77+.19*noise(i.world.xy*2.7+i.world.z*.38)+.075*noise(i.world.xy*35.7);
                    float3 spill=(doorway*float3(.26,.19,.122)+coolWall*float3(.078,.110,.121)
                        +returns*float3(.027,.040,.045)+.012)*contact;
                    if(_Mode>=33.5) {
                        float pressure=.62+.24*noise(xy*1.72)+.14*noise(xy*8.6);
                        float2 wire=abs(frac(float2(xy.x+xy.y,xy.x-xy.y)*12.5)-.5);
                        float etch=.95+.05*smoothstep(.03,.13,min(wire.x,wire.y));
                        return fixed4(_Color.rgb*pressure*etch*lighting.x*.62,1);
                    }
                    return fixed4(_Color.rgb*spill*grain*lighting.x,1);
                }
                if(_Mode>=34.5 && _Mode<36.5) {
                    const float2 halfExtent=float2(3.60,2.55);
                    float2 at=i.world.xz-float2(0,-.45);
                    float2 around=abs(at);
                    float2 uvRug=at/halfExtent;
                    float2 edge=halfExtent-around;
                    float e=min(edge.x,edge.y);
                    float under=exp(-dot(at/float2(2.44,1.37),at/float2(2.44,1.37))*1.40);
                    float2 feet=(abs(i.world.xz-float2(0,_PropContact.y))-_PropContact.xz)/float2(.21,.23);
                    float footprint=exp(-dot(feet,feet)*1.75)*_PropContact.w;
                    float pool=exp(-dot((at-float2(-.15,-.54))/float2(3.08,1.72),(at-float2(-.15,-.54))/float2(3.08,1.72)));
                    float rebound=floorRebound(i.world.xz,lampData.xyz,targetData.xyz);
                    float3 illumination=float3(.078,.076,.068)+pool*float3(.50,.40,.26)
                        +rebound*float3(.145,.106,.064)+cone*float3(.085,.059,.030);
                    if(_Mode>=35.5) {
                        float index=floor((at.x+3.6)*33.5);
                        float slot=frac((at.x+3.6)*33.5);
                        float fiber=hash(float2(index,7.44));
                        clip(min(.35-abs(slot-.5),(-edge.y<.021 ? .24 : .095+.116*fiber)+edge.y));
                        return fixed4(_Color.rgb*(.62+.37*fiber)*illumination*.91*lighting.x,1);
                    }
                    float3 cream=float3(.43,.285,.136);
                    float3 ink=float3(.053,.081,.078);
                    float3 rust=float3(.29,.089,.056);
                    float a=atan2(uvRug.y,uvRug.x);
                    float m=length(uvRug*float2(1.04,1.13))/(1+.13*cos(a*8)+.052*cos(a*16));
                    float medallion=1-smoothstep(.435,.465,m);
                    float center=1-smoothstep(.285,.309,m);
                    float contour=1-smoothstep(.013,.029,abs(m-.426));
                    float2 cell=frac(at*float2(1.05,1.18)+float2(.5,.5))-.5;
                    float rosette=length(cell)/(1+.25*cos(atan2(cell.y,cell.x)*6));
                    float flower=(1-smoothstep(.105,.142,rosette))*(.45+.55*smoothstep(.49,.57,m));
                    float vine=1-smoothstep(.014,.036,abs(abs(cell.y)-.24+.11*cos(cell.x*6.283)));
                    float3 woven=lerp(_Color.rgb,rust,vine*.52);
                    woven=lerp(woven,cream,flower*.54);
                    woven=lerp(woven,ink,medallion*.91);
                    woven=lerp(woven,rust,center*.88);
                    woven=lerp(woven,cream,contour*.65+flower*center*.28);
                    // Parallel guard stripes, with a chain of little palmettes on the wide band.
                    float rail=1-smoothstep(.026,.048,abs(e-.177));
                    float railInner=1-smoothstep(.019,.040,abs(e-.584));
                    float wide=smoothstep(.19,.254,e)*(1-smoothstep(.485,.548,e));
                    float along=edge.x<edge.y ? at.y : at.x;
                    float2 chain=float2(frac(along*1.72+.5)-.5,(e-.371)*2.22);
                    float palmette=1-smoothstep(.22,.285,abs(chain.x)+abs(chain.y));
                    float knot=1-smoothstep(.063,.116,length(chain*float2(.78,1.4)));
                    woven=lerp(woven,ink,wide*.91);
                    float2 petal=abs(chain)-float2(.183,.044);
                    float thread=1-smoothstep(.058,.093,length(petal*float2(.95,1.7)));
                    float ring=1-smoothstep(.012,.036,abs(length(chain*float2(.78,1.40))-.162));
                    woven=lerp(woven,rust,wide*ring*.65);
                    woven=lerp(woven,cream,saturate((rail+railInner)*.76+wide*(palmette*.53+knot*.22+thread*.38)));
                    float nap=.84+.22*noise(at*float2(17,26))+.10*noise(at*float2(155,191));
                    float abrasion=noise(at*.92+float2(19,3))*.11;
                    float3 wool=lerp(woven*nap,cream*.72,abrasion*(.52+.48*pool));
                    return fixed4(wool*illumination*(1-saturate(under*.29+footprint))*lighting.x,1);
                }
                if(_Mode>=36.5 && _Mode<37.5) {
                    // Ink etching on old paper: a river receding into layered hills.
                    float2 matEdge=min(uv,1-uv);
                    float imageArea=smoothstep(.096,.102,matEdge.x)*smoothstep(.131,.139,matEdge.y);
                    float keyline=smoothstep(.077,.082,matEdge.x)*smoothstep(.103,.109,matEdge.y)
                        *(1-smoothstep(.110,.118,min(matEdge.x,matEdge.y)));
                    float2 q=(uv-float2(.10,.135))/float2(.80,.73);
                    float ridge0=.58+.11*noise(float2(2.6*q.x,8))+.17*noise(float2(q.x*5.7,3.8));
                    float ridge1=.44+.13*noise(float2(3.9*q.x,2.1))+.15*noise(float2(q.x*8.1,7.3));
                    float hills=smoothstep(-.003,.009,ridge0-q.y)*.27+smoothstep(-.003,.009,ridge1-q.y)*.38;
                    float riverCenter=.57+.13*sin(q.y*9.1+.78);
                    float riverWidth=lerp(.26,.021,saturate(q.y/.56));
                    float river=(1-smoothstep(riverWidth*.89,riverWidth,abs(q.x-riverCenter)))*(1-smoothstep(.47,.56,q.y));
                    float marks=.70+.30*noise(q*float2(94,267));
                    float ink=saturate(hills*(1-river*.83)*marks+.16*(1-smoothstep(.05,.20,q.y))*(1-river));
                    float fibers=.89+.17*noise(uv*244.0)+.07*noise(uv*34.0);
                    float3 tone=_Color.rgb*(1-.19*keyline)*fibers;
                    tone=lerp(tone,lerp(tone*.84,float3(.082,.069,.055),ink),imageArea);
                    return fixed4(tone*(.20+cone*.085)*float3(1,.93,.84)*lighting.x,1);
                }
                if(_Mode>=37.5 && _Mode<41.5) {
                    float3 n=normalize(i.normal);
                    float3 v=normalize(_WorldSpaceCameraPos-i.world);
                    float spot=saturate(dot(n,l)*.61+.39);
                    // Local bounce from the tabletop separates the materials, not the whole scene.
                    float wash=.24+spot*.14+cone*(.26+spot*.47);
                    float glint=pow(saturate(dot(n,normalize(l+v))),23)*(.07+cone*.13);
                    float2 at=uv*float2(1,1);
                    float3 tone=_Color.rgb;
                    if(_Mode<38.5) {
                        float seam=abs(frac(at.x-at.y*1.52+.13*noise(at*22))-.5);
                        float veinWave=sin(at.y*148+at.x*12+4*noise(at*float2(8,19)));
                        float veins=smoothstep(.78,.97,veinWave)*(.4+.6*noise(at*28));
                        tone*=.79+.31*noise(at*float2(42,19))+.13*noise(at*148)
                            -.20*smoothstep(.463,.494,seam)-.16*veins;
                        glint*=.19;
                    } else if(_Mode<39.5) {
                        float ridge=smoothstep(.024,.043,abs(abs(at.y-.5)-.35));
                        float foil=1-ridge;
                        float crest=1-smoothstep(.22,.31,length(float2(abs(frac(at.x*2)-.5),at.y-.5)*float2(1.46,1.10)));
                        float engraving=.56+.44*sin(205*at.x+45*at.y);
                        tone=lerp(float3(.29,.036,.027),_Color.rgb,saturate(foil+crest*.64));
                        tone*=.80+.20*engraving;
                        glint*=.35+foil*.9+crest*.39;
                    } else if(_Mode<40.5) {
                        float flake=noise(at*float2(115,43));
                        float crust=.67+.35*flake+.19*noise(at*float2(29,15));
                        tone*=crust*(.86+.14*cos(at.y*41+flake*3.1));
                        // Heat leaks through a few cracks in the ash, not through the wrapper.
                        float3 ashHot=_ScratchIntroSmokeSource.xyz-i.world-float3(0,.020,0);
                        float heat=exp(-dot(ashHot,ashHot)*720)*
                            smoothstep(.49,.75,noise(i.world.xy*116+i.world.z*67));
                        return fixed4(tone*wash*lighting.x+
                            float3(.99,.16,.017)*heat*coalBreath(fx.x)*lerp(.66,1,smoothstep(.025,.43,lighting.x)),1);
                    } else {
                        // Live carbon under a porous ash crust; emission is not tied to the lamp cone.
                        float crack=noise(i.world.xy*61.0+i.world.z*37.0);
                        float pores=smoothstep(.30,.73,crack);
                        float heart=pow(pores,2.1)*coalBreath(fx.x);
                        float3 warm=lerp(float3(.14,.021,.005),tone*(.55+heart*.65),.23+pores*.77);
                        warm+=float3(.22,.092,.012)*heart;
                        return fixed4(warm*lerp(.82,1,smoothstep(.025,.43,lighting.x)),1);
                    }
                    return fixed4((tone*wash+glint*float3(.86,.64,.36))*lighting.x,1);
                }
                bool powerKey=_Mode>=41.5 && _Mode<42.5;
                if(_Mode<.5 || (_Mode>=20.5 && _Mode<30.5) || powerKey) {
                    float3 n=normalize(i.normal);
                    float3 v=normalize(_WorldSpaceCameraPos-i.world);
                    float ndl=saturate(dot(n,l));
                    float wrapped=saturate((dot(n,l)+.35)/1.35);
                    float lit=lampData.w+cone*(ndl+fill*wrapped)*lighting.y;
                    lit+=fill*cone*.35;
                    float spec=pow(saturate(dot(n,normalize(l+v))),32)*cone*.065*lighting.y;
                    float rim=pow(1-saturate(dot(n,v)),3)*cone*.035;
                    // Glancing key light only inside the lamp pool; preserve silhouettes outside it.
                    float grazing=pow(saturate(dot(n,l)*.65+.35),2.0)*cone*contrast.w;
                    lit+=grazing*lighting.y;
                    // Grain cannot illuminate unlit surfaces. Preserve a very small amount of silhouette detail.
                    float grain=(noise(i.world.xy*170+i.world.z*39)-.5)*.065*_SurfaceDetail*lit;
                    float mono=dot(_Color.rgb,float3(.299,.587,.114));
                    float3 baseTone=lerp(_Color.rgb,float3(mono,mono,mono),.15);
                    if(_Mode>=20.5 && _Mode<22.5) {
                        float along=_Mode<21.5?i.world.x:i.world.y;
                        float across=_Mode<21.5?i.world.z+i.world.y*.6:i.world.x+i.world.z*.25;
                        float warp=noise(float2(along*.95,across*4.2))*.29;
                        float fine=sin((across+warp*.74)*63.0);
                        float broad=noise(float2(along*.6,across*11.5));
                        float pores=smoothstep(.70,.95,noise(float2(along*29,across*115)));
                        baseTone*=.84+.24*broad+.062*fine-.10*pores;
                        float sheen = pow(saturate(dot(n,normalize(l+v))),10);
                        spec=spec*.53+sheen*cone*(.017+.013*broad);
                    }
                    if(_Mode>=22.5 && _Mode<23.5) {
                        float row=abs(frac(uv.y*15.0)-.5);
                        float slot=(1-smoothstep(.12,.22,row))*smoothstep(.074,.10,min(uv.x,1-uv.x));
                        slot*=smoothstep(.06,.085,min(uv.y,1-uv.y));
                        baseTone*=lerp(1,.17,slot);
                        spec*=1-.83*slot;
                    }
                    if(_Mode>=23.5 && _Mode<24.5) {
                        // Baked contact response on the floor only; no scene light or moving shadow.
                        float2 rel=i.world.xz-float2(0,_PropContact.y);
                        float2 nearest=abs(rel)-_PropContact.xz;
                        float2 feet=nearest/float2(.21,.23);
                        float under=exp(-dot(rel/float2(2.22,1.10),rel/float2(2.22,1.10))*1.65)*.32;
                        float contact=exp(-dot(feet,feet)*1.75)*_PropContact.w;
                        float occlusion=1-saturate(under+contact);
                        // Chevron parquet in world units: alternate grain direction with the cuts.
                        float2 xy=i.world.xz+float2(.37,.08);
                        float lane=floor(xy.x/.94);
                        float across=frac(xy.x/.94);
                        float mirrored=lerp(across,1-across,step(.5,frac(lane*.5)));
                        float along=(xy.y+mirrored*.79)/.49;
                        float2 plank=float2(lane,floor(along));
                        float edgeLong=min(frac(along),1-frac(along));
                        float edgeEnd=min(across,1-across);
                        float seamLong=1-smoothstep(.008,.028,edgeLong);
                        float seamEnd=1-smoothstep(.006,.018,edgeEnd);
                        float plankTone=hash(plank+float2(5.7,13));
                        float broad=noise(float2(mirrored*2.7,along*17)+plankTone*71);
                        float pore=noise(float2(mirrored*16,along*151));
                        float curl=sin(along*86+mirrored*4.7+3.1*broad);
                        float join=max(seamLong,seamEnd);
                        baseTone*=(.73+.33*plankTone+.17*broad+.06*pore+.04*curl)*(1-join*.72);
                        float rearBounce=exp(-dot((i.world.xz-float2(0,2.55))/float2(5.5,2.6),(i.world.xz-float2(0,2.55))/float2(5.5,2.6)));
                        float rebound=floorRebound(i.world.xz,lampData.xyz,targetData.xyz);
                        float spill=exp(-dot((i.world.xz-float2(-.37,-2.62))/float2(4.8,5.5),(i.world.xz-float2(-.37,-2.62))/float2(4.8,5.5)));
                        lit+=rearBounce*.092+rebound*.172+spill*.176*(.81+.28*plankTone);
                        spec+=spill*.025*pow(1-saturate(abs(dot(n,v))),4)*(1-join);
                        lit*=occlusion;
                        spec*=occlusion;
                        rim*=occlusion;
                    }
                    if(_Mode>=24.5 && _Mode<25.5) {
                        float2 surface=i.world.xy+float2(i.world.z*.38,i.world.z*.17);
                        float stipple=noise(surface*92.0)-.5;
                        float patina=noise(surface*3.1)-.5;
                        baseTone*=1+.09*stipple+.14*patina;
                        spec*=.83+.18*patina;
                    }
                    if(_Mode>=25.5 && _Mode<27.5)
                    {
                        // Only the actual rear set receives this pool of bounced light.
                        float2 wallUV=(i.world.xy-float2(-3.05,1.88))*float2(.19,.35);
                        float pool=exp(-dot(wallUV,wallUV));
                        float falloff=smoothstep(-1.35,-.65,i.world.y)*(1-smoothstep(3.35,6.45,i.world.y));
                        float mottling=.87+.25*noise(i.world.xy*1.84)+.075*noise(i.world.xy*44.0);
                        float panelLine=_Mode<26.5 ? 1 : .78+.27*noise(i.world.xy*float2(2.4,10.5));
                        float penumbra=smoothstep(.22,.62,noise(float2(i.world.x*.48+i.world.y*.59,1.31)));
                        float shade=(.018+(.365+.061*penumbra)*pool*falloff)*mottling*panelLine;
                        if(i.world.z<3.26 && _Mode<26.5) shade*=.64;
                        return fixed4(baseTone*shade*float3(1,.95,.85)*lighting.x,1);
                    }
                    if(_Mode>=27.5 && _Mode<28.5)
                    {
                        float brush=noise(float2(i.world.x*21.0+i.world.z*8.0,i.world.y*270.0))-.5;
                        float glint=pow(saturate(dot(n,normalize(l+v))),10);
                        spec=spec*.50+glint*cone*(.052+.035*brush);
                        rim*=1.24;
                        baseTone*=.87+.22*brush;
                    }
                    if(_Mode>=28.5 && _Mode<29.5)
                    {
                        float3 local=mul(unity_WorldToObject,float4(i.world,1)).xyz;
                        float azimuth=atan2(local.y,local.x);
                        float ridge=.50+.50*cos(azimuth*32.0);
                        float sideWall=smoothstep(.096,.117,length(local.xy))*smoothstep(-.075,-.036,local.z);
                        baseTone*=1-.24*ridge*sideWall;
                        spec*=1+.76*ridge*sideWall;
                    }
                    if(_Mode>=29.5 && !powerKey)
                    {
                        float3 eye=normalize(l+v);
                        float reflected=pow(saturate(dot(n,eye)),17);
                        float glaze=noise(i.world.xz*41.0)-.5;
                        float rimRing=smoothstep(.02,.089,uv.y)*(1-smoothstep(.115,.23,abs(uv.y-.57)));
                        float clayFoot=1-smoothstep(.026,.154,uv.y);
                        baseTone*=.80+.16*glaze+.17*rimRing;
                        baseTone=lerp(baseTone,float3(.17,.101,.052),clayFoot*.43);
                        float copperEdge=exp(-pow((uv.y-.58)*21,2.0));
                        lit+=.12+.05*rimRing;
                        spec+=cone*(reflected*.20+.018*rimRing)*lighting.y+.024*copperEdge;
                        rim*=1.52;
                    }
                    // Warm reflection off the tabletop, confined to the actual right-hand control bay.
                    float2 keyBounce=(i.world.xy-float2(1.60,1.46))/float2(.43,1.18);
                    float onBay=smoothstep(1.19,1.33,i.world.x)*(1-smoothstep(1.94,2.06,i.world.x));
                    float bounced=.23*exp(-dot(keyBounce,keyBounce))*onBay * (1-smoothstep(-.86,-.73,i.world.z));
                    lit+=bounced*saturate(-n.z*.55+.45);
                    float2 tableBounce=(i.world.xz-float2(-.37,-.43))/float2(2.24,1.55);
                    float bouncePool=exp(-dot(tableBounce,tableBounce)*1.3);
                    float nearTable=(1-smoothstep(1.35,1.94,i.world.y));
                    float footLift=exp(-pow((abs(i.world.x)-2.11)*.87,2)-pow((i.world.z+.64)*.66,2));
                    lit+=nearTable*(bouncePool*.135+footLift*.082);
                    if(_Mode>=20.5 && _Mode<22.5)
                    {
                        // Only the two wood materials receive the low reflected light from the rug.
                        float belowApron=1-smoothstep(.08,.51,i.world.y);
                        float rebound=floorRebound(i.world.xz,lampData.xyz,targetData.xyz);
                        float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                        float grazingEdge=pow(1-saturate(abs(dot(n,eye))),2.0);
                        lit+=belowApron*rebound*(.25+.16*grazingEdge);
                        rim+=belowApron*rebound*.035*grazingEdge;
                    }
                    float3 shaded=max(0,baseTone*(lit+grain)*noir.rgb+noir.rgb*(spec+rim));
                    if(_Mode>=29.5 && !powerKey) {
                        float3 hot=_ScratchIntroSmokeSource.xyz-i.world-float3(0,.020,0);
                        float bounce=exp(-dot(hot,hot)*96)*saturate(dot(n,normalize(hot))*.62+.38);
                        shaded+=float3(.19,.035,.005)*bounce*coalBreath(fx.x)*step(.001,_ScratchIntroSmokeSource.w);
                    }
                    if(powerKey) {
                        // Matte plastic lit only by the room, never by cursor or the standby jewel.
                        float bevel=pow(1-saturate(dot(n,v)),2.0);
                        shaded*=1+.22*bevel;
                    }
                    if(_ScratchIntroStandbyLens.w>.5 && (_Mode<.5 || (_Mode>=24.5 && _Mode<25.5))) {
                        // The separate standby jewel can reflect on the bezel, not the moving key.
                        float3 jewel=(i.world-_ScratchIntroStandbyLens.xyz)/float3(.22,.18,.11);
                        float reflection=exp(-dot(jewel,jewel)*1.45)*saturate(-n.z*.65+.35);
                        float3 tint=lerp(float3(.20,.032,.011),float3(.055,.108,.037),smoothstep(.03,.55,fx.y));
                        shaded+=tint*reflection*fx.w*.57;
                    }
                    return fixed4(shaded*lighting.x,1);
                }
                if(_Mode<1.5) {
                    float reflection=glassReflection(i.world,i.normal,l,cone);
                    float edge=pow(saturate(length(p)*1.6),3);
                    float sheen=exp(-pow((uv.x+.22*uv.y-.42)*8,2))*exp(-pow((uv.y-.78)*3,2))*.009*cone;
                    return fixed4((_Color.rgb*(1-edge*.5)*(lampData.w+cone*.68)+(reflection+sheen)*lighting.y*.82)*noir.rgb*lighting.x,1);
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
                    float reflection=glassReflection(i.world,i.normal,l,cone);
                    float3 off=(float3(.030,.029,.026)*(lampData.w+cone*.68)+reflection*lighting.y*.82)*noir.rgb*lighting.x;
                    float lockOn=1-crt.x*unstable*(.5+.5*sin(crt.z*41.0));
                    float match=saturate(_ScratchIntroPhosphorMatch);
                    float3 phosphor=(_Color.rgb*lerp(vignette,max(vignette,.68),match)+grain)*lockOn;
                    // Match the handoff's first menu frame instead of cutting from deep
                    // CRT green to the substantially lighter, less saturated UI curtain.
                    float3 menuGreen=float3(.133,.238,.201)*lerp(.91,1.04,vignette);
                    phosphor=lerp(phosphor,menuGreen+grain*.25,match);
                    float brand=_ScratchIntroBrandOpacity*_ScratchIntroActive;
                    if (brand>.002) {
                        // Surface UV follows the authored curved glass, not a HUD rectangle.
                        float2 signUV=(uv-float2(.50,.50))/float2(.675,.142)+.5;
                        float sweepMask=.85+.15*smoothstep(.12,.82,frac(uv.y*128.0));
                        float videoSoftness=lerp(.96,.75,saturate(reflection*2.7));
                        phosphor+=brandPhosphor(signUV)*brand*sweepMask*videoSoftness*lerp(.62,1,vignette);
                    }
                    return fixed4(lerp(off,phosphor,fx.y),1);
                }
                if(_Mode<3.5) return fixed4(_Color.rgb*noir.rgb*lighting.x*(lampData.w+cone*.68),_Color.a);
                if(_Mode<4.5) {
                    float a=step(.73,frac(uv.y*128))*.19*lerp(1,.24,saturate(_ScratchIntroPhosphorMatch));
                    clip(a-.01); return fixed4(0,0,0,a);
                }
                if(_Mode<5.5) {
                    float edge=pow(saturate(1-4*dot(p,p)),3.0);
                    // Continuous object-space variation: never hash a per-pixel world grid.
                    float seed=sin(unity_ObjectToWorld._m03*1.7+unity_ObjectToWorld._m23*2.9)*.5+.5;
                    float2 flow=uv+float2(fx.x*.021,-fx.x*.075);
                    float curl=noise(float2(flow.y*3.4,fx.x*.08+seed*3))*1.5-.75;
                    flow.x+=curl*.42;
                    float2 warp=float2(noise(flow*3.8+17),noise(flow*4.5-9))-.5;
                    float n=noise(flow*float2(5.8,2.4)+warp*2.7)*.67+noise(flow*float2(13,6)+warp*3)*.33;
                    float filamentWidth=lerp(3.2,4.3,noise(flow*1.6+seed));
                    float ridge=(n-.55)*filamentWidth*1.6;
                    float filaments=exp(-ridge*ridge)*smoothstep(.22,.74,noise(flow*2.2+seed));
                    float ribbon=exp(-pow((uv.x-.5-.22*sin(flow.y*5.0+seed*8.0))*4.2,2));
                    float fine=noise(flow*float2(9.0,3.8)+warp*3.1);
                    float fineRidge=(fine-.51)*7.0;
                    float strata=exp(-fineRidge*fineRidge)*smoothstep(.25,.78,n);
                    float mist=smoothstep(.36,.88,n)*.035;
                    float a=saturate(edge*(filaments*.085+strata*ribbon*.10+mist)*lighting.x*lighting.z*(.035+cone*.965));
                    return fixed4(_Color.rgb,a);
                }
                if((_Mode>5.5 && _Mode<6.5) || _Mode>8.5) {
                    // Integrate light scattering in two disjoint world-space slabs.
                    // Scene depth testing occludes the rear slab behind the cabinet.
                    float4 atmosphere=_ScratchIntroActive>.5 ? _ScratchIntroAtmosphere : float4(.64,.42,.32,.68);
                    float4 air=_ScratchIntroActive>.5 ? _ScratchIntroAir : float4(.10,.045,.62,1.25);
                    float4 depths=_ScratchIntroActive>.5 ? _ScratchIntroVolume : float4(-7.5,-2.4,.85,.72);
                    float4 room=_ScratchIntroActive>.5 ? _ScratchIntroRoomSmoke : float4(-20,1.65,.85,1);
                    float4 polish=_ScratchIntroActive>.5 ? _ScratchIntroAtmospherePolish : float4(.075,.8,1.4,.12);
                    float4 screenRegion=_ScratchIntroActive>.5 ? _ScratchIntroScreenRegion : float4(-.37,2.03,1.47,1.08);
                    bool nearRoom=_Mode>12.5;
                    float nearZ=nearRoom ? room.x : (_Mode>8.5 ? depths.x : depths.y);
                    float farZ=nearRoom ? depths.x : (_Mode>8.5 ? depths.y : depths.z);
                    float3 camera=_WorldSpaceCameraPos;
                    float3 ray=i.world-camera;
                    if(ray.z<=.001 || camera.z>=farZ) return fixed4(0,0,0,0);
                    nearZ=max(nearZ,camera.z+.03);
                    if(farZ<=nearZ) return fixed4(0,0,0,0);
                    const int steps=12;
                    float dz=(farZ-nearZ)/steps;
                    float sum=0;
                    float veil=0;
                    float smokeVolume=0;
                    float oldSmoke=0;
                    float oldSmokeLit=0;
                    float sideSmokeLit=0;
                    [loop] for(int j=0;j<steps;j++) {
                        float z=nearZ+(j+.5)*dz;
                        float3 samplePos=camera+ray*((z-camera.z)/ray.z);
                        float scatter=volumeScatter(samplePos,lampData,targetData,softness,feather,atmosphere.w,air.z,fx.x);
                        sum+=scatter*dz;
                        smokeVolume+=upperSmoke(samplePos,fx.x,air.xy)*scatter*dz;
                        float suspended=roomSmoke(samplePos,fx.x,room.z)*dz;
                        oldSmoke+=suspended;
                        oldSmokeLit+=suspended*scatter;
                        // Grazing indirect spill on foreground clouds, from the same practical's side.
                        // Spatial mask, not a camera-space fog overlay: the periphery remains dark.
                        // Align the foreground spill to the actual lamp axis rather than a fixed left-hand source.
                        float spillX=lerp(targetData.x,lampData.x,.65);
                        float3 sideOffset=(samplePos-float3(spillX,3.0,-6.0))*float3(.30,.55,.19);
                        float spill=exp(-dot(sideOffset,sideOffset)*1.25);
                        spill*=smoothstep(-15,-9,samplePos.z)*(1-smoothstep(-3.2,-1.5,samplePos.z));
                        float streak=noise(float2(samplePos.x*.72+samplePos.z*.23-fx.x*.035,samplePos.y*1.24+samplePos.z*.14));
                        sideSmokeLit+=suspended*spill*smoothstep(.28,.78,streak)*contrast.y*.12;
                        float3 offset=(samplePos-float3(-.2,3.1,-.5))*float3(.22,.26,.30);
                        float falloff=exp(-dot(offset,offset)*2.1);
                        veil+=falloff*(.64+.36*noise(samplePos.xy*.65+samplePos.z*.4+fx.x*.013))*scatter*dz;
                    }
                    float3 dustPos=camera+ray*((lerp(nearZ,farZ,.36)-camera.z)/ray.z);
                    float3 dustPos2=camera+ray*((lerp(nearZ,farZ,.75)-camera.z)/ray.z);
                    float dustLight=volumeScatter(dustPos,lampData,targetData,softness,feather,atmosphere.w,air.z,fx.x);
                    float dustLight2=volumeScatter(dustPos2,lampData,targetData,softness,feather,atmosphere.w,air.z,fx.x);
                    float dust=(dustMotes(dustPos.xy+dustPos.z*.37,fx.x*atmosphere.z,air.w,polish.x)*dustLight+
                        dustMotes(dustPos2.xy+dustPos2.z*.37+float2(7.23,2.71),fx.x*atmosphere.z*.8,air.w*.86,polish.x)*dustLight2)*atmosphere.y*.88;
                    // Reserve the physical glass area: fade motes projected onto it, not the upper air.
                    float screenZ=-.975;
                    float3 screenPoint=camera+ray*((screenZ-camera.z)/ray.z);
                    float2 screenUV=abs(screenPoint.xy-screenRegion.xy)/max(screenRegion.zw,float2(.01,.01));
                    float screenMask=1-smoothstep(.78,1.16,max(screenUV.x,screenUV.y));
                    dust*=1-polish.y*screenMask;
                    float boundsFade=smoothstep(0,.15,uv.x)*smoothstep(0,.15,1-uv.x)*smoothstep(0,.15,uv.y)*smoothstep(0,.15,1-uv.y);
                    float shaft=sum*.064*lighting.w;
                    float haze=veil*.020*atmosphere.x;
                    float litSmoke=smokeVolume*.19*depths.w;
                    // Faint foreground veil, confined to the lit volume rather than an overall brightness lift.
                    float foreground=0;
                    if(_Mode>8.5) {
                        float3 mid=camera+ray*((lerp(nearZ,farZ,.52)-camera.z)/ray.z);
                        float3 softRegion=(mid-float3(-.6,3.2,-2.8))*float3(.26,.30,.45);
                        foreground=exp(-dot(softRegion,softRegion))*sum*.055*polish.w;
                    }
                    // Extinction and scattering are distinct: accumulated smoke dims the background,
                    // while the oscillating lamp picks out lighter clouds inside it.
                    float roomAlpha=(1-exp(-oldSmoke*room.y*contrast.z))*boundsFade;
                    float roomLit=saturate((oldSmokeLit*2.35+sideSmokeLit)/max(.001,oldSmoke)*contrast.x);
                    // Extinction stays independent of voltage; only the illuminated smoke radiates.
                    float3 smokeTint=lerp(float3(.92,.82,.70)*noir.w,float3(.58,.47,.35),roomLit)*lighting.x;
                    float baseAlpha=saturate((shaft+haze+litSmoke+foreground)*lighting.x*boundsFade);
                    float dustAlpha=saturate(dust*lighting.x*boundsFade);
                    float a=1-(1-roomAlpha)*(1-baseAlpha)*(1-dustAlpha);
                    float3 shaftTint=lerp(_Color.rgb,float3(.70,.56,.39),.72)*noir.rgb;
                    float3 premul=smokeTint*roomAlpha+shaftTint*baseAlpha*(1-roomAlpha);
                    premul=premul*(1-dustAlpha)+float3(.72,.60,.44)*dustAlpha;
                    return fixed4(premul/max(.001,a),a);
                }
                if(_Mode<7.5) {
                    float expand=smoothstep(.17,.90,fx.y);
                    float thickness=lerp(.0025,.45,expand);
                    float core=exp(-pow(p.y/max(.0025,thickness),2)*3.2);
                    float halo=exp(-abs(p.y)/max(.005,thickness*2.6))*.21;
                    float xMask=1-smoothstep(.46,.5,abs(p.x));
                    float redSpread=exp(-abs(p.y)/max(.009,thickness*2.9))*(1-smoothstep(.25,.69,expand))*.095;
                    float a=saturate((core+halo+redSpread)*fx.z*xMask);
                    float tint = redSpread/max(.002,core+halo+redSpread);
                    float3 phosphor=lerp(float3(.82,.96,1),_Color.rgb,expand);
                    clip(a-.002); return fixed4(lerp(phosphor,float3(.53,.21,.115),tint),a);
                }
                float3 lensNormal=normalize(i.normal);
                float lensFace=pow(saturate(dot(lensNormal,normalize(_WorldSpaceCameraPos-i.world))),2.1);
                float3 ledColor=lerp(float3(1,.19,.075),float3(.53,.87,.29),smoothstep(.02,.53,fx.y));
                float glow=fx.w*(.59+.40*lensFace);
                return fixed4(float3(.057,.025,.007)*lighting.x+ledColor*glow,1);
            }
            ENDCG
        }
    }
}