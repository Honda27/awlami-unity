// VolumetricFog.shader — ضباب حجمي حقيقي لـURP 2022.3: ray-march على العمق.
// كل بكسل بيمشي من الكاميرا لنقطة السطح بخطوات محدودة، ويجمع كثافة الضباب
// اللي بتقل مع الارتفاع. الناتج بيتضاف على الصورة قبل الـpost-processing،
// فالـBloom والـACES بيشتغلوا عليه.
Shader "Awlamy/VolumetricFog"
{
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.78, 0.72, 0.60, 1)
        _Density ("Density", Float) = 0.030
        _HeightFalloff ("Height Falloff", Float) = 0.35
        _FogBase ("Fog Base Y", Float) = 0
        _MaxDistance ("Max Distance", Float) = 90
        _Steps ("Steps", Int) = 16
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "VolumetricFog"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D_X(_SourceTex); SAMPLER(sampler_SourceTex);
            float4x4 _InvViewProj;
            float4 _FogColor;
            float _Density, _HeightFalloff, _FogBase, _MaxDistance;
            int _Steps;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings  { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            float Density(float3 p)
            {
                float h = exp(-_HeightFalloff * max(0.0, p.y - _FogBase));
                return _Density * h;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float3 scene = SAMPLE_TEXTURE2D_X(_SourceTex, sampler_SourceTex, uv).rgb;

                #if UNITY_REVERSED_Z
                    float rawDepth = SampleSceneDepth(uv);
                #else
                    float rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, SampleSceneDepth(uv));
                #endif
                float3 wpos = ComputeWorldSpacePosition(uv, rawDepth, _InvViewProj);
                float3 ro = _WorldSpaceCameraPos;
                float3 rd = wpos - ro;
                float dist = min(length(rd), _MaxDistance);
                rd = normalize(rd);

                float stepLen = dist / max(1, _Steps);
                float acc = 0;
                // إزاحة بكسلية بالـdither عشان الخطوات ماتبانش كخطوط
                float jitter = frac(sin(dot(uv * _ScreenParams.xy, float2(12.9898, 78.233))) * 43758.5453);
                float t = stepLen * jitter;
                [loop] for (int s = 0; s < _Steps; s++)
                {
                    acc += Density(ro + rd * t) * stepLen;
                    t += stepLen;
                }
                float a = 1.0 - exp(-acc);
                return half4(lerp(scene, _FogColor.rgb, saturate(a)), 1);
            }
            ENDHLSL
        }
    }
}
