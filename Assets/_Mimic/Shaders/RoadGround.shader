// The road maps' floor (2026-12-16, the user's call: walk on along the road "like the gif", no fades): the ground
// from the crest at the road's far end down past the screen's bottom, drawn per pixel from two tiles seen from above,
// the road's and the ground's by its sides, laid on the floor in the field's perspective and scrolled by how far the
// slime has walked (CorridorView). The quad (object space -0.5..0.5) maps to the logical px in _Rect.
// The field's camera: vanishing point (360, _Horizon); the floor's lines across, X - 360 = (x - 360 - _CamX) *
// (Y - _Horizon) / _Hc, are the sim floor's (so the road lies where the painted one did); depth z = _Depth / (Y -
// _Horizon). Over the crest (_Crest) the painted picture shows: the landmark and what is far.
// The fence's rails (2026-12-16, the simple maps) are drawn here too, on the fence's upright plane on each side
// (x = 360 +- _Fence.x): per pixel, the depth where the ray meets that plane and the height up it, read from _FenceTex
// (one gap between posts across, the ground up to the fence's height), so they run off in perspective and scroll with
// the walk; the posts are CorridorView's props, drawn over them.
Shader "Mimic/RoadGround"
{
    Properties
    {
        _RoadTex ("Road (top-down, seamless)", 2D) = "grey" {}
        _SideTex ("Ground by the road (top-down, seamless)", 2D) = "grey" {}
        _Rect ("Logical px the quad covers", Vector) = (0, 0, 720, 1280)
        _Horizon ("Vanishing point y (logical)", Float) = 172
        _Crest ("Where the ground starts (logical y)", Float) = 289
        _CrestSoft ("Crest blend (logical px)", Float) = 4
        _Hc ("Lateral: sim units a logical px per unit of (Y - horizon)", Float) = 354.5
        _Depth ("Depth: z * (Y - horizon)", Float) = 100000
        _CamX ("Eye pan (sim units)", Float) = 0
        _Road ("Walked (sim units)", Float) = 0
        _RoadHalf ("Half the road's width (sim units)", Float) = 360
        _EdgeSoft ("Road edge blend (sim units)", Float) = 24
        _EdgeDark ("Road edge darkening", Float) = 0.25
        _EdgeWave ("Road edge wobble: sim units, radians a depth unit", Vector) = (0, 0.1, 0, 0)
        _FenceTex ("Fence rails (u: one post gap, v: ground to top)", 2D) = "black" {}
        _Fence ("Fence: plane x from the middle, px tall a px across, post gap, nearest depth", Vector) = (200, 70, 120, 150)
        _FenceOn ("Fence rails on", Float) = 0
        _RoadTile ("Sim units a road tile covers", Float) = 400
        _SideTile ("Sim units a ground tile covers", Float) = 500
        _Vignette ("Bottom dark from y, full at y, amount; side amount", Vector) = (700, 1700, 0.2, 0.14)
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Haze ("Haze at the crest (alpha = amount)", Color) = (0, 0, 0, 0)
        _HazeFrom ("Haze starts at this share of the crest's depth", Float) = 0.4
        _Shade ("Shade", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 logical : TEXCOORD0;
                float2 world : TEXCOORD1;
            };

            TEXTURE2D(_RoadTex);
            SAMPLER(sampler_RoadTex);
            TEXTURE2D(_SideTex);
            SAMPLER(sampler_SideTex);
            TEXTURE2D(_FenceTex);
            SAMPLER(sampler_FenceTex);
            float4 _FieldClip;

            CBUFFER_START(UnityPerMaterial)
                float4 _RoadTex_ST;
                float4 _SideTex_ST;
                float4 _FenceTex_ST;
                float4 _Rect;
                float _Horizon;
                float _Crest;
                float _CrestSoft;
                float _Hc;
                float _Depth;
                float _CamX;
                float _Road;
                float _RoadHalf;
                float _EdgeSoft;
                half _EdgeDark;
                float4 _EdgeWave;
                float4 _Fence;
                half _FenceOn;
                float _RoadTile;
                float _SideTile;
                float4 _Vignette;
                half4 _Tint;
                half4 _Haze;
                half _HazeFrom;
                half _Shade;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.world = TransformObjectToWorld(v.positionOS).xy;
                float2 t = v.positionOS.xy + 0.5;
                o.logical = float2(lerp(_Rect.x, _Rect.z, t.x), lerp(_Rect.w, _Rect.y, t.y));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_FieldClip.z > _FieldClip.x)
                {
                    float2 lo = i.world - _FieldClip.xy;
                    float2 hi = _FieldClip.zw - i.world;
                    clip(min(min(lo.x, lo.y), min(hi.x, hi.y)));
                }
                half alpha = saturate((i.logical.y - _Crest) / max(_CrestSoft, 1e-3));
                float crestZ = _Depth / max(_Crest - _Horizon, 1.0);
                float dx = i.logical.x - 360.0;

                // The ground (shown only under the crest; computed everywhere, it costs little).
                float dy = max(i.logical.y - _Horizon, 1.0);
                float z = _Depth / dy;
                float x = dx * _Hc / dy + 360.0 + _CamX;
                float2 p = float2(x, z + _Road);
                half3 road = SAMPLE_TEXTURE2D(_RoadTex, sampler_RoadTex, p / _RoadTile).rgb;
                half3 side = SAMPLE_TEXTURE2D(_SideTex, sampler_SideTex, p / _SideTile).rgb;
                // The edge wobbles like a drawn grass fringe, differently on each side.
                float sgn = x < 360.0 ? -1.0 : 1.0;
                float w = (z + _Road) * _EdgeWave.y + sgn * 1.7;
                float out_ = abs(x - 360.0) - _RoadHalf + _EdgeWave.x * (sin(w) + 0.5 * sin(w * 2.7 + 0.9));
                half onRoad = 1.0 - smoothstep(-_EdgeSoft, _EdgeSoft, out_);
                half3 c = lerp(side, road, onRoad);
                // A darker line along the road's edge, so its border reads.
                c *= 1.0 - _EdgeDark * saturate(1.0 - abs(out_) / max(_EdgeSoft, 1e-3));
                // Haze toward the crest, like the painted far end.
                c = lerp(c, _Haze.rgb, _Haze.a * saturate((z / crestZ - _HazeFrom) / max(1.0 - _HazeFrom, 1e-3)));

                // The fence's rails, on the plane on this pixel's side: where the ray meets it (fdy: that row's Y -
                // horizon), how far up it (fv: 0 the ground, 1 the fence's top), sampled every pixel and masked after.
                float lat = (dx < 0.0 ? -_Fence.x : _Fence.x) - _CamX;
                float fdy = dx * _Hc / lat;
                float fz = _Depth / max(fdy, 1e-3);
                float fv = (_Horizon + fdy - i.logical.y) / max(_Fence.y * fdy / _Hc, 1e-3);
                half4 rail = SAMPLE_TEXTURE2D(_FenceTex, sampler_FenceTex, float2((fz + _Road) / _Fence.z, fv));
                half fa = rail.a * _FenceOn * step(1e-3, fdy) * step(0.0, fv) * step(fv, 1.0) * step(_Fence.w, fz) * step(fz, crestZ);
                rail.rgb = lerp(rail.rgb, _Haze.rgb, _Haze.a * saturate((fz / crestZ - _HazeFrom) / max(1.0 - _HazeFrom, 1e-3)));

                half a = fa + alpha * (1.0 - fa);
                clip(a - 0.001);
                c = (rail.rgb * fa + c * alpha * (1.0 - fa)) / max(a, 1e-3);
                c *= _Tint.rgb;
                // Darker toward the screen's bottom and sides.
                c *= 1.0 - _Vignette.z * saturate((i.logical.y - _Vignette.x) / max(_Vignette.y - _Vignette.x, 1.0));
                half side01 = saturate((abs(dx) - 180.0) / 180.0);
                c *= 1.0 - _Vignette.w * side01 * side01;
                alpha = a;
                return half4(c * _Shade, alpha * _Tint.a);
            }
            ENDHLSL
        }
    }
}
