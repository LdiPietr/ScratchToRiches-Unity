Shader "Scratchaholic/CRT Overlay"
{
 Properties {
  _MainTex ("Game framebuffer", 2D) = "white" {}
  _Intensity ("CRT intensity", Range(0,1)) = 0.82
  _Scanlines ("Scanline depth", Range(0,0.5)) = 0.44
  _LinePitch ("Scanline pitch at 1080p", Range(2,6)) = 5
  _Vignette ("Tube edge shading", Range(0,0.5)) = 0.27
  _Phosphor ("RGB phosphor mask", Range(0,0.15)) = 0.10
  _Brightness ("Brightness compensation", Range(0,0.3)) = 0.22
  _PixelBlock ("Maximum pixel size at 1080p", Range(1,6)) = 4
  _Bloom ("CRT bloom", Range(0,0.4)) = 0.128
  _BloomRadius ("Bloom radius at 1080p", Range(1,6)) = 3
  _FineDetail ("Fine stroke retention", Range(0,1)) = 0.94
  [HideInInspector] _CRTDiagnostic ("QA diagnostic mode", Float) = 0
 }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vertCRT
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   // Keep framebuffer coordinates at full precision even on low precision GPUs.
   struct CRTInterpolators {
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   CRTInterpolators vertCRT(appdata_img v) {
    CRTInterpolators o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(CRTInterpolators,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.texcoord.xy;
    return o;
   }
   sampler2D_float _MainTex;
   float4 _MainTex_TexelSize;
   float _Intensity, _Scanlines, _LinePitch, _Vignette, _Phosphor, _Brightness;
   float _PixelBlock, _Bloom, _BloomRadius, _FineDetail, _CRTDiagnostic;
   // Explicit RGB differences avoid any dependence on a global luma constant.
   float Contrast(float3 a, float3 b) {
    float3 d=abs(a-b);
    return max(d.r,max(d.g,d.b));
   }
   float _ScratchCRTStrength, _ScratchCRTOverride;
   float3 SampleExact(float2 uv) {
    return tex2Dlod(_MainTex,float4(saturate(uv),0,0)).rgb;
   }
   float3 Bright(float2 uv) {
    float3 c = tex2D(_MainTex,saturate(uv)).rgb;
    return c*smoothstep(0.40,0.86,dot(c,float3(0.2126,0.7152,0.0722)));
   }
   float4 frag(CRTInterpolators i):SV_Target {
    // GPU signature: proves the imported V9 fragment actually ran.
    if (_CRTDiagnostic > 0.5 && _CRTDiagnostic < 1.5) return float4(41.0/255.0,149.0/255.0,237.0/255.0,1);
    float strength=saturate(lerp(_Intensity,_ScratchCRTStrength,saturate(_ScratchCRTOverride)));
    if (strength <= 0.0001) return tex2D(_MainTex,i.uv);
    float2 size=max(abs(_MainTex_TexelSize.zw),float2(1,1));
    float2 texel=1.0/size;
    // All source taps land on exact texel centres, not interpolated half-pixels.
    float2 pixel=clamp(floor(i.uv*size),0.0,size-1.0)+0.5;
    float2 uv=pixel*texel;
    float scale=size.y/1080.0;
    // Coarse source sampling produces intentional stair-stepped edges.
    float block=max(1.0,floor(lerp(1.0,_PixelBlock,strength)*scale+0.5));
    float2 snapped=(floor(pixel/block)*block+floor(block*0.5)+0.5)*texel;
    snapped=clamp(snapped,texel*0.5,1.0-texel*0.5);
    float3 source=SampleExact(uv);
    if (_CRTDiagnostic > 2.5 && _CRTDiagnostic < 3.5) return float4(source,1);
    float3 coarse=SampleExact(snapped);
    // Keep fine high-contrast strokes without disabling the raster on large shapes.
    // The full framebuffer has no text mask, so this is deliberately edge-adaptive.
    float2 lo=float2(0.5,0.5), hi=size-lo;
    float dl=Contrast(source,SampleExact(clamp(pixel-float2(1,0),lo,hi)/size));
    float dr=Contrast(source,SampleExact(clamp(pixel+float2(1,0),lo,hi)/size));
    float db=Contrast(source,SampleExact(clamp(pixel-float2(0,1),lo,hi)/size));
    float dt=Contrast(source,SampleExact(clamp(pixel+float2(0,1),lo,hi)/size));
    // Opposite high-contrast neighbours identify thin strokes, whereas a single
    // contrast step is usually a broad edge. RGB also protects coloured lettering.
    float fine=max(min(dl,dr),min(db,dt));
    float edgeContrast=max(max(dl,dr),max(db,dt));
    float mismatch=Contrast(source,coarse);
    float protect=saturate(_FineDetail)*max(smoothstep(0.025,0.16,fine),0.60*smoothstep(0.035,0.22,edgeContrast));
    // Independent safety net: a high-contrast texel must not disappear entirely
    // even if neighbour detection is unavailable on a specific backend.
    protect=max(protect,0.84*saturate(_FineDetail)*smoothstep(0.08,0.40,mismatch));
    if (_CRTDiagnostic > 3.5) return float4(fine,edgeContrast,saturate(_FineDetail),1);
    if (_CRTDiagnostic > 1.5) return float4(protect,protect,protect,1);
    float raster=smoothstep(0.0,0.45,strength)*(1.0-protect);
    float3 color=lerp(source,coarse,raster);
    // Localized glow sampled from actual bright framebuffer pixels.
    float2 r=texel*max(1.0,_BloomRadius*scale);
    float3 halo=(Bright(uv+float2(r.x,0))+Bright(uv-float2(r.x,0))+Bright(uv+float2(0,r.y))+Bright(uv-float2(0,r.y)))*0.15;
    halo+=(Bright(uv+r)+Bright(uv-r)+Bright(uv+float2(r.x,-r.y))+Bright(uv+float2(-r.x,r.y)))*0.10;
    // Soft headroom avoids a white wash on already bright ticket artwork.
    color+=halo*_Bloom*strength*float3(1.0,0.95,0.86)*(1.0-saturate(color));
    float detail=lerp(0.6,1.0,smoothstep(480.0,1080.0,size.y));
    // Wider, more distinct dark raster bands remain visible at normal viewing size.
    float scan=pow(saturate(0.5+0.5*cos(6.2831853*pixel.y/max(2.0,_LinePitch*scale))),1.35);
    float luma=dot(saturate(color),float3(0.2126,0.7152,0.0722));
    float beam=1.0-_Scanlines*detail*scan*lerp(1.0,0.55,luma)*(1.0-0.35*protect);
    float edge=smoothstep(0.62,1.22,length(abs(uv*2.0-1.0)*float2(0.82,0.92)));
    float shade=1.0-_Vignette*edge;
    float phase=fmod(floor(pixel.x),3.0);
    float3 mask=1.0-_Phosphor*smoothstep(540.0,1080.0,size.y)*(1.0-float3(1.0-step(0.5,abs(phase)),1.0-step(0.5,abs(phase-1.0)),1.0-step(0.5,abs(phase-2.0))));
    float3 gain=beam*shade*mask*(1.0+_Brightness*detail);
    // No UV distortion: input coordinates remain aligned.
    return float4(saturate(color*lerp(float3(1,1,1),gain,strength)),1);
   }
   ENDCG
  }
 }
 Fallback Off
}
