// Unlit sprite in greys: the texture's luminance x renderer colour, normal blend. The part of an item's picture
// still to charge (ItemView): drawn only on the far side of the charge line, _ChargeLine (a world-space point in xy and
// the normal toward the grey part in zw, set per renderer through a MaterialPropertyBlock; zero shows it all). A clip in
// the shader rather than a SpriteMask, which cost two stencil draws an item (2026-12-17). Works on SpriteRenderer (flip,
// colour).
Shader "Mimic/SpriteGrey"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 positionWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            CBUFFER_END

            // Per renderer (MaterialPropertyBlock), so outside the material's buffer.
            float4 _ChargeLine;

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();
                v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                float3 positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.positionWS = positionWS.xy;
                o.uv = v.uv;
                o.color = v.color * unity_SpriteColor;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                clip(dot(i.positionWS - _ChargeLine.xy, _ChargeLine.zw));
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                // Rec. 709 weights: the project works in linear colour.
                half grey = dot(t.rgb, half3(0.2126, 0.7152, 0.0722));
                half4 c = i.color * half4(grey, grey, grey, t.a);
                return half4(c.rgb * c.a, c.a);
            }
            ENDHLSL
        }
    }
}
