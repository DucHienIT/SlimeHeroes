// The baked corridor re-projected for the eye pan (demo: drawCorridor runs R.proj with camX every frame).
// The mesh is the demo's own floor / wall / ceiling quads at camX = 0; TEXCOORD1.x holds each vertex's
// perspective factor s, so shifting x by _Pan * s gives exactly the quads the demo draws at that camX.
// _Bob is the head bob, _ClipRect the view (object space: xMin, yMin, xMax, yMax): from under the HUD down past any
// screen's bottom since 2026-12-16, so a picture zoomed on the walk to the next tunnel goes on down over its near floor.
// The walk to the next tunnel (CorridorView) zooms the picture about the gate (_Zoom: scale, then the point),
// mirrors it (_Flip, the mesh is symmetric) and softens its edges (_Edge: width in uv, x and y; 0 = hard).
// _Shade darkens it (0 = black: the dark outside the dungeon a run's arrival walks in from).
Shader "Mimic/CorridorPan"
{
    Properties
    {
        _MainTex ("Corridor", 2D) = "white" {}
        _Alpha ("Alpha", Float) = 1
        _Pan ("Pan per unit of s", Float) = 0
        _Bob ("Bob", Float) = 0
        _ClipRect ("Clip rect (object space)", Vector) = (-100, -100, 100, 100)
        _Zoom ("Zoom (scale, about x, about y)", Vector) = (1, 0, 0, 0)
        _Flip ("Mirrored", Float) = 0
        _Edge ("Soft edge (uv)", Vector) = (0, 0, 0, 0)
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
                float2 uv : TEXCOORD0;
                float2 depth : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Alpha;
                float _Pan;
                float _Bob;
                float4 _ClipRect;
                float4 _Zoom;
                half _Flip;
                float4 _Edge;
                half _Shade;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS;
                p.xy = _Zoom.yz + (p.xy - _Zoom.yz) * _Zoom.x;
                p.x += _Pan * v.depth.x;
                p.y += _Bob;
                o.local = p.xy;
                o.positionCS = TransformObjectToHClip(p);
                o.uv = float2(lerp(v.uv.x, 1 - v.uv.x, _Flip), v.uv.y);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 lo = i.local - _ClipRect.xy;
                float2 hi = _ClipRect.zw - i.local;
                clip(min(min(lo.x, lo.y), min(hi.x, hi.y)));
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                // The mesh runs past the picture (uv outside 0..1); only a picture drawn smaller than the view shows it.
                float2 edge = min(i.uv, 1 - i.uv) / max(_Edge.xy, 1e-4);
                c.rgb *= _Shade;
                c.a *= _Alpha * smoothstep(0, 1, saturate(min(edge.x, edge.y)));
                return c;
            }
            ENDHLSL
        }
    }
}
