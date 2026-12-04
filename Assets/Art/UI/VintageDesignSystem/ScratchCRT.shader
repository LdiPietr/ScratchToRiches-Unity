Shader "Scratchaholic/CRT Overlay"
{
 Properties {
  _MainTex ("Game framebuffer", 2D) = "white" {}
  _Intensity ("CRT intensity", Range(0,1)) = 0.82
  _Scanlines ("Scanline depth", Range(0,0.5)) = 0.276
  _LinePitch ("Scanline pitch at 1080p", Range(2,6)) = 3
  _Vignette ("Tube edge shading", Range(0,0.5)) = 0.16
  _Phosphor ("RGB phosphor mask", Range(0,0.15)) = 0.045
  _Brightness ("Brightness compensation", Range(0,0.3)) = 0.14
  _PixelBlock ("Maximum pixel size at 1080p", Range(1,6)) = 4
  _Bloom ("CRT bloom", Range(0,0.4)) = 0.128
  _BloomRadius ("Bloom radius at 1080p", Range(1,6)) = 3
  _FineDetail ("Fine stroke retention", Range(0,1)) = 0.82
 }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _MainTex_TexelSize;
   float _Intensity, _Scanlines, _LinePitch, _Vignette, _Phosphor, _Brightness;
   float _PixelBlock, _Bloom, _BloomRadius, _FineDetail;
   const float3 LumaWeights = float3(0.2126,0.7152,0.0722);
   float Luma(float3 c) { return dot(c,LumaWeights); }
   float ThinContrast(float a, float b) {
    // Opposite neighbours must both be lighter or both darker than the centre.
    return max(0.0,max(min(a,b),min(-a,-b)));
   }
   float _ScratchCRTStrength, _ScratchCRTOverride;
   float3 Bright(float2 uv) {
    float3 c = tex2D(_MainTex,saturate(uv)).rgb;
    return c*smoothstep(0.40,0.86,dot(c,float3(0.2126,0.7152,0.0722)));
   }
   half4 frag(v2f_img i):SV_Target {
    float strength=saturate(lerp(_Intensity,_ScratchCRTStrength,saturate(_ScratchCRTOverride)));
    if (strength <= 0.0001) return tex2D(_MainTex,i.uv);
    float2 size=max(abs(_MainTex_TexelSize.zw),float2(1,1));
    float2 texel=1.0/size;
    float2 uv=i.uv;
    float2 pixel=uv*size;
    float scale=size.y/1080.0;
    // Coarse source sampling produces intentional stair-stepped edges.
    float block=max(1.0,floor(lerp(1.0,_PixelBlock,strength)*scale+0.5));
    float2 snapped=(floor(pixel/block)*block+floor(block*0.5)+0.5)*texel;
    snapped=clamp(snapped,texel*0.5,1.0-texel*0.5);
    float3 source=tex2D(_MainTex,uv).rgb;
    float3 coarse=tex2D(_MainTex,snapped).rgb;
    // Keep fine high-contrast strokes without disabling the raster on large shapes.
    // The full framebuffer has no text mask, so this is deliberately edge-adaptive.
    float2 d=texel*max(1.0,1.5*scale);
    float center=Luma(source);
    float dl=center-Luma(tex2D(_MainTex,saturate(uv-float2(d.x,0))).rgb);
    float dr=center-Luma(tex2D(_MainTex,saturate(uv+float2(d.x,0))).rgb);
    float db=center-Luma(tex2D(_MainTex,saturate(uv-float2(0,d.y))).rgb);
    float dt=center-Luma(tex2D(_MainTex,saturate(uv+float2(0,d.y))).rgb);
    float fine=max(ThinContrast(dl,dr),ThinContrast(db,dt));
    float edgeContrast=max(max(abs(dl),abs(dr)),max(abs(db),abs(dt)));
    float protect=saturate(_FineDetail)*max(smoothstep(0.045,0.23,fine),0.38*smoothstep(0.07,0.30,edgeContrast));
    float raster=smoothstep(0.0,0.45,strength)*(1.0-protect);
    float3 color=lerp(source,coarse,raster);
    // Localized glow sampled from actual bright framebuffer pixels.
    float2 r=texel*max(1.0,_BloomRadius*scale);
    float3 halo=(Bright(uv+float2(r.x,0))+Bright(uv-float2(r.x,0))+Bright(uv+float2(0,r.y))+Bright(uv-float2(0,r.y)))*0.15;
    halo+=(Bright(uv+r)+Bright(uv-r)+Bright(uv+float2(r.x,-r.y))+Bright(uv+float2(-r.x,r.y)))*0.10;
    // Soft headroom avoids a white wash on already bright ticket artwork.
    color+=halo*_Bloom*strength*float3(1.0,0.95,0.86)*(1.0-saturate(color));
    float detail=lerp(0.6,1.0,smoothstep(480.0,1080.0,size.y));
    float scan=0.5+0.5*cos(6.2831853*pixel.y/max(2.0,_LinePitch*scale));
    float luma=dot(saturate(color),float3(0.2126,0.7152,0.0722));
    float beam=1.0-_Scanlines*detail*scan*lerp(1.0,0.55,luma)*(1.0-0.35*protect);
    float edge=smoothstep(0.62,1.22,length(abs(uv*2.0-1.0)*float2(0.82,0.92)));
    float shade=1.0-_Vignette*edge;
    float phase=fmod(floor(pixel.x),3.0);
    float3 mask=1.0-_Phosphor*smoothstep(540.0,1080.0,size.y)*(1.0-float3(1.0-step(0.5,abs(phase)),1.0-step(0.5,abs(phase-1.0)),1.0-step(0.5,abs(phase-2.0))));
    float3 gain=beam*shade*mask*(1.0+_Brightness*detail);
    // No UV distortion: input coordinates remain aligned.
    return half4(saturate(color*lerp(float3(1,1,1),gain,strength)),1);
   }
   ENDCG
  }
 }
 Fallback Off
}
