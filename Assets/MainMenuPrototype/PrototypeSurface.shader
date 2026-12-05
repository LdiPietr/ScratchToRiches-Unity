Shader "Scratchaholic/Prototype CRT Surface"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Mode ("Surface mode", Float) = 0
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
            float _Mode;
            float _ScratchIntroActive;
            float4 _ScratchIntroLighting, _ScratchIntroLamp, _ScratchIntroTarget, _ScratchIntroFx;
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
                float4 lighting = _ScratchIntroActive > .5 ? _ScratchIntroLighting : float4(1,1.35,1.45,1.65);
                float4 lampData = _ScratchIntroActive > .5 ? _ScratchIntroLamp : float4(-2.3,5.9,-2.5,.055);
                float4 targetData = _ScratchIntroActive > .5 ? _ScratchIntroTarget : float4(0,1.75,-.32,.895);
                float4 fx = _ScratchIntroActive > .5 ? _ScratchIntroFx : float4(0,1,1,1);
                if(_Mode<.5) {
                    float3 l=normalize(lampData.xyz-i.world);
                    float cone=smoothstep(targetData.w-.12,targetData.w+.035,dot(-l,normalize(targetData.xyz-lampData.xyz)));
                    float lit=lampData.w+cone*max(0,dot(normalize(i.normal),l))*lighting.y;
                    return fixed4(_Color.rgb*lit*lighting.x,1);
                }
                if(_Mode<1.5) {
                    float reflection=exp(-pow((uv.x-.26)*3.3,2)-pow((uv.y-.78)*5,2))*.10;
                    return fixed4((_Color.rgb+reflection*lighting.y)*lighting.x,1);
                }
                if(_Mode<2.5) {
                    float vignette=saturate(1-1.6*dot(p,p));
                    float grain=hash(floor(uv*float2(512,384)))*.018;
                    float reflection=exp(-pow((uv.x-.26)*3.3,2)-pow((uv.y-.78)*5,2))*.10;
                    float3 off=(float3(.023,.035,.034)+reflection*lighting.y)*lighting.x;
                    return fixed4(lerp(off,_Color.rgb*vignette+grain,fx.y),1);
                }
                if(_Mode<3.5) return fixed4(_Color.rgb*lighting.x,_Color.a);
                if(_Mode<4.5) {
                    float a=step(.73,frac(uv.y*128))*.19;
                    clip(a-.01); return fixed4(0,0,0,a);
                }
                if(_Mode<5.5) {
                    float edge=pow(saturate(1-4*dot(p,p)),2);
                    float2 flow=uv+float2(fx.x*.045,-fx.x*.025);
                    float2 warp=float2(noise(flow*3.5+17),noise(flow*4.2-9))-.5;
                    float n=noise(flow*5.5+warp*2)*.62+noise(flow*12+warp*3)*.38;
                    float wisps=smoothstep(.22,.86,n);
                    float a=saturate(edge*wisps*.40*lighting.x*lighting.z);
                    clip(a-.008); return fixed4(_Color.rgb,a);
                }
                if(_Mode<6.5) {
                    float width=lerp(.48,.08,uv.y);
                    float a=saturate(pow(saturate(1-abs(p.x)/width),1.6)*sin(uv.y*3.14159)*.19*lighting.x*lighting.w);
                    clip(a-.008); return fixed4(_Color.rgb,a);
                }
                if(_Mode<7.5) { float a=fx.z; clip(a-.002); return fixed4(_Color.rgb,a); }
                return fixed4(lerp(float3(.17,.12,.045),_Color.rgb,fx.w)*lighting.x,1);
            }
            ENDCG
        }
    }
}