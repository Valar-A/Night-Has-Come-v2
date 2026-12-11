Shader "FigmaUI/LiveClassroom"
{
 Properties { [PerRendererData] _MainTex ("Classroom image", 2D) = "white" {} _Home ("Main menu shade", Float) = 1 }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"

   sampler2D _MainTex;
   float4 _Crop, _Parallax;
   float _WeatherTime, _Flash, _NearFlash, _Home;
   struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
   struct Fragment { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
   Fragment vert(Vertex input)
   {
       Fragment output;
       output.position = UnityObjectToClipPos(input.position);
       output.uv = float2(input.uv.x, 1.-input.uv.y);
       output.color = input.color;
       return output;
   }

   // Window coordinates and compositing are taken from the approved weather.js.
float hash(float2 cell) {
  return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
}
float stripe(float offset, float width) {
  return 1.0 - smoothstep(width * 0.55, width, abs(offset));
}
float windowMask(float2 uv) {
  float2 p = uv * float2(1672., 941.);
  float x = p.x - 1140.;
  float opening = smoothstep(1135., 1150., p.x) * (1. - smoothstep(1630., 1644., p.x))
    * smoothstep(75. - .53 * x, 83. - .53 * x, p.y)
    * (1. - smoothstep(412. + .012 * x, 420. + .012 * x, p.y));
  float frames = max(max(stripe(p.x - 1202. + .020 * (p.y - 210.), 5.), stripe(p.x - 1311., 12.)),
    stripe(p.x - 1481. - .016 * (p.y - 205.), 11.));
  frames = max(frames, stripe(p.y - (205. - .49 * x), 7.));
  frames = max(frames, stripe(p.y - (316. - .35 * x), 7.));
  frames = max(frames, stripe(p.y - (377. - .171 * x), 7.));
  return opening * (1. - frames);
}
float rain(float2 uv, float cols, float rows, float speed, float width, float stretch) {
  float2 p = float2((uv.x - uv.y * .074) * cols, uv.y * rows - _WeatherTime * speed);
  float2 id = floor(p);
  float seed = hash(id);
  float2 f = frac(p);
  float center = .14 + .72 * hash(id + 17.);
  float end = .23 + .58 * hash(id + 9.);
  float along = f.y - end;
  float streak = stripe(f.x - center, width) * smoothstep(-stretch, -.022, along)
    * (1. - smoothstep(-.009, .032, along));
  return streak * smoothstep(.35, .79, seed);
}
float3 droplets(float2 uv, float2 grid, float speed, float seed, float flowing) {
  float2 cell = floor(uv * grid);
  float2 pos = frac(uv * grid);
  float key = hash(cell + seed);
  float phase = frac(_WeatherTime * speed + key * 21.);
  float x = .19 + .62 * hash(cell + seed + 11.);
  float y = lerp(.24 + .48 * hash(cell + seed + 6.),
    .10 + .79 * pow(smoothstep(.26, 1., phase), 1.9), flowing);
  x += flowing * .035 * sin(phase * 11. + key * 7.);
  float grow = smoothstep(.02, .35, phase) * (1. - smoothstep(.86, 1., phase));
  float radius = lerp(.075, .18, key) * lerp(.65, 1.22, flowing) * lerp(.26, 1., grow);
  float2 delta = pos - float2(x, y);
  float2 lens = delta * float2(1., lerp(1., .76, flowing)) / radius;
  float r = length(lens);
  float mask = (1. - smoothstep(.73, 1.04, r)) * grow * step(.4, key);
  float trail = stripe(delta.x, radius * .24)
    * smoothstep(-.52, -.08, delta.y) * (1. - smoothstep(-.10, .012, delta.y))
    * flowing * smoothstep(.43, .68, phase) * step(.48, key);
  float2 bend = -delta / grid * (1.5 + .55 * (1. - clamp(r,0.,1.)));
  return float3(bend * mask + float2(delta.x * -.002 * trail, 0.), max(mask, trail * .48));
}
float3 sampleRoom(float2 uv) { float3 rgb = tex2D(_MainTex, clamp(float2(uv.x,1.-uv.y), .001, .999)).rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
    rgb = LinearToGammaSpace(rgb);
    #endif
    return rgb; }
float frameShadow(float2 uv) {
  float x = (uv.x - .93) / (.20 + uv.y * .88) + .46 * (uv.y - .57);
  float y = (uv.y - .52) / max(.16, .36 + (uv.x - .48) * .91);
  float bars = max(stripe(frac(x * 7.3 + .23) - .5, .070),
    stripe(frac(y * 6.1 + .13) - .5, .082));
  return bars * smoothstep(.45, .64, uv.y);
}
float4 Weather(float2 uv, float x) {
  float pane = windowMask(uv);
  float right = smoothstep(.40, .69, x);
  float energy = clamp(_Flash / lerp(.31, .62, _NearFlash), 0., 1.);
  if (pane < .002 && energy * right < .002) return float4(0,0,0,0);

  float3 base = sampleRoom(uv);
  float3 lens = float3(0.,0.,0.);
  float streaks = 0.;
  if (pane > .002) {
    streaks = rain(uv, 182., 27., 3.4, .16, .30) * .058
      + rain(uv, 238., 23., 5.1, .12, .43) * .083
      + rain(uv, 301., 19., 7.7, .085, .55) * .077;
    lens = droplets(uv, float2(133., 75.), .19, 2., 0.)
      + droplets(uv, float2(94., 53.), .13, 47., 1.)
      + droplets(uv, float2(56., 32.), .105, 83., 1.) * .66;
  }
  float wet = min(lens.z, 1.) * pane;
  float weatherAlpha = clamp(max(wet * .85, streaks * pane * 1.65), 0., .95);
  float2 moonDistance = (uv - float2(.943,.083)) * float2(1.,.56);
  float halo = (1. - smoothstep(.022, .115, length(moonDistance))) * pane;
  float windowWash = energy * pane * (.96 + .04 * halo);
  float roomWash = energy * right;
  float frame = frameShadow(uv) * _NearFlash;
  float floorBounce = .72 + .28 * smoothstep(.29, .60, uv.y);
  float3 roomAdd = lerp(float3(.006,.010,.018), float3(.080,.108,.148) * floorBounce, _NearFlash);
  float3 roomLight = base + roomWash * roomAdd * (1. - .86 * frame) * (1. - pane);
  roomLight -= roomWash * .020 * frame * (1. - pane);
  float3 sky = lerp(float3(.76,.87,1.), float3(.89,.95,1.), _NearFlash);
  float3 lit = lerp(roomLight, sky + base * .055 + (.07 * halo), windowWash);
  float3 refracted = sampleRoom(uv + lens.xy) * .70
    + (sampleRoom(uv + lens.xy + float2(.0014, -.0008)) + sampleRoom(uv + lens.xy + float2(-.0014, .0008))) * .15;
  float3 wetDelta = (refracted - base) * wet * .77
    + float3(.18,.25,.32) * smoothstep(.12, .63, wet) * (.10 + .22 * smoothstep(.0001,.0018,-lens.y));
  float3 delta = lit - base + (1. - windowWash * .8) *
    (wetDelta + (streaks * pane) * float3(.44,.62,.83));
  float alpha = clamp(max(max(weatherAlpha, windowWash), roomWash * lerp(.55, .95, _NearFlash)), 0., 1.);
  if (alpha < .003) return float4(0,0,0,0);
  return float4(clamp(base + delta / alpha, 0., 1.), alpha);
}

   // CSS gradients are interpolated in premultiplied sRGB.
   float4 Stop(float4 rgba) { return float4(rgba.rgb * rgba.a, rgba.a); }
   float4 Across(float x, float4 a, float4 b, float bAt, float4 c, float cAt, float4 d)
   {
       if (x < bAt) return lerp(a,b,x/bAt);
       if (x < cAt) return lerp(b,c,(x-bAt)/(cAt-bAt));
       return lerp(c,d,(x-cAt)/(1.-cAt));
   }
   // theme.css: body[data-screen=home] .shade and the default .shade used by every other screen.
   float4 ShadeAcross(float x)
   {
       float4 home = Across(x, Stop(float4(4,10,22,250) / 255.), Stop(float4(7,18,34,217) / 255.), .28,
           Stop(float4(8,24,47,94) / 255.), .65, Stop(float4(9,29,53,25) / 255.));
       float4 other = Across(x, Stop(float4(4,10,22,245) / 255.), Stop(float4(7,18,34,204) / 255.), .27,
           Stop(float4(13,30,54,144) / 255.), .67, Stop(float4(9,29,53,53) / 255.));
       return lerp(other, home, _Home);
   }
   float4 ShadeVertical(float y)
   {
       float4 home = Stop(float4(3,10,22,220) / 255.) * saturate((y-.66)/.34)
           + Stop(float4(4,13,29,179) / 255.) * saturate((.24-y)/.24);
       float4 other = Stop(float4(3,10,22,238) / 255.) * saturate((y-.65)/.35)
           + Stop(float4(4,13,29,134) / 255.) * saturate((.26-y)/.26);
       return lerp(other, home, _Home);
   }
   float3 SaturateRoom(float3 rgb)
   {
       float luma = dot(rgb, float3(.213,.715,.072));
       return saturate(lerp(luma.xxx,rgb,1.12));
   }
   float4 frag(Fragment input) : SV_Target
   {
       float2 screen = input.uv;
       float2 world = (screen - .5 - _Parallax.xy) / 1.035 + .5;
       float2 uv = _Crop.xy + world * _Crop.zw;
       float4 rainAndLight = Weather(uv,world.x);
       float3 rgb = lerp(sampleRoom(uv),rainAndLight.rgb,rainAndLight.a);
       rgb = SaturateRoom(rgb * .87);

       float4 across = ShadeAcross(screen.x);
       float4 vertical = ShadeVertical(screen.y);
       float4 shade = across + vertical * (1. - across.a);
       float open = saturate(_Flash / lerp(.31,.62,_NearFlash)) * lerp(.12,.28,_NearFlash);
       shade *= 1. - open * saturate((screen.x - .40) / .34);
       rgb = saturate(rgb * (1. - shade.a) + shade.rgb);
       #ifndef UNITY_COLORSPACE_GAMMA
       rgb = GammaToLinearSpace(rgb);
       #endif
       return float4(rgb,input.color.a);
   }
   ENDCG
  }
 }
}
