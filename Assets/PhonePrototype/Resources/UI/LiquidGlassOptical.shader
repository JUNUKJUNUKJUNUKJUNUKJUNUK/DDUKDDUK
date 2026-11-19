Shader "TteokBangatgan/UI/OpticalGlass"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI shape", 2D) = "white" {}
        _Color ("Material tint multiplier", Color) = (1,1,1,1)
        _RefractionStrength ("Refraction multiplier", Range(0,2)) = 1
        _BlurRadius ("Blur multiplier", Range(0,2)) = 1
        _HighlightIntensity ("Highlight multiplier", Range(0,2)) = 1
        _LightDirection ("Reflection light direction", Vector) = (-.45,.75,1,0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _LGSharp, _LGBlurSmall, _LGBlurLarge;
            float4 _LGOutputSize, _ClipRect, _Color, _LightDirection;
            float _LGAvailable, _RefractionStrength, _BlurRadius, _HighlightIntensity;
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float4 local:TEXCOORD1; float4 optics:TEXCOORD2; float4 finish:TEXCOORD3; };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float4 local:TEXCOORD0; float4 optics:TEXCOORD1; float4 finish:TEXCOORD2; float4 screen:TEXCOORD3; float2 world:TEXCOORD4; };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = v.vertex.xy;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.vertex);
                o.color = v.color * _Color; o.local = v.local; o.optics = v.optics; o.finish = v.finish;
                return o;
            }
            // Rounded superellipse distance and its analytic gradient, including straight edges.
            float shape(float2 p, float2 halfSize, float r, out float2 normal)
            {
                float2 q = abs(p) - (halfSize - r);
                float2 a = max(q,0);
                float norm = pow(a.x*a.x*a.x + a.y*a.y*a.y + 1e-5, 1.0/3.0);
                float2 g = dot(a,a) > .0001 ? a*a : (q.x > q.y ? float2(1,0) : float2(0,1));
                normal = normalize(g + 1e-5) * sign(p);
                return norm + min(max(q.x,q.y),0) - r;
            }
            fixed4 frag(v2f i):SV_Target
            {
                bool disabled = i.finish.w < -2;
                float response = disabled ? 0 : i.finish.w;
                float compression = 1 - .035 * response;
                float2 halfSize = max(i.local.zw * .5 * compression, 1);
                float radius = min(i.optics.x, min(halfSize.x,halfSize.y));
                float2 outward;
                float d = shape(i.local.xy, halfSize, radius, outward);
                float aa = max(fwidth(d), .6);
                float coverage = 1 - smoothstep(-aa*.5,aa*.5,d);
                [branch] if (_LGAvailable < .5)
                {
                    fixed3 solid = disabled ? lerp(i.color.rgb,dot(i.color.rgb,float3(.2126,.7152,.0722)).xxx,.55) : i.color.rgb;
                    float alpha = coverage * i.color.a;
                    #ifdef UNITY_UI_CLIP_RECT
                    alpha *= UnityGet2DClipping(i.world,_ClipRect);
                    #endif
                    #ifdef UNITY_UI_ALPHACLIP
                    clip(alpha-.001);
                    #endif
                    return fixed4(solid,alpha);
                }
                float edge = saturate(1 + d / max(i.optics.w, 1));
                float slope = edge*edge*1.7;
                float3 normal = normalize(float3(outward*slope,1));
                float3 ray = refract(float3(0,0,-1), normal, 1.0/1.46);
                float scale = rcp(max(fwidth(i.local.x), .001));
                float2 uv = i.screen.xy/i.screen.w;
                float2 displacement = ray.xy * i.optics.z * _RefractionStrength * scale * _LGOutputSize.zw;
                float2 sampleUV = clamp(uv + displacement, _LGOutputSize.zw, 1 - _LGOutputSize.zw);
                float blur = i.optics.y * _BlurRadius;
                fixed3 sharp = tex2D(_LGSharp,sampleUV).rgb;
                fixed3 nearBlur = tex2D(_LGBlurSmall,sampleUV).rgb;
                fixed3 farBlur = tex2D(_LGBlurLarge,sampleUV).rgb;
                fixed3 background = lerp(lerp(sharp,nearBlur,saturate(blur/6)),farBlur,saturate((blur-6)/18));
                float tint = disabled ? max(i.finish.y,.75) : i.finish.y;
                fixed3 color = lerp(background,i.color.rgb,tint);
                // Air/glass Fresnel + a directional specular lobe, not a uniform outline.
                float3 halfVector = normalize(normalize(_LightDirection.xyz)+float3(0,0,1));
                float specular = pow(saturate(dot(normal,halfVector)),60);
                float fresnel = .035 + .965*pow(1-saturate(normal.z),5);
                float light = saturate(dot(outward,normalize(_LightDirection.xy)));
                float rim = exp(-abs(d+1.6)*.75);
                float innerRim = exp(-abs(d+5)*.65) * edge;
                float intensity = i.finish.x * _HighlightIntensity * (1 + response*.35) * (disabled ? .35 : 1);
                float luminance = dot(background,float3(.2126,.7152,.0722));
                float reflection = (specular*.26 + rim*(.05+.42*light) + innerRim*.08*light + fresnel*.4)*intensity;
                color += fixed3(1,.97,.91)*reflection*(.8+.2*(1-luminance));
                color *= 1 - edge*.085*(1-light); // Thickness on the unlit side.
                if (disabled) color = lerp(color,dot(color,float3(.2126,.7152,.0722)).xxx,.55);
                float2 unused;
                float sd = shape(i.local.xy-float2(0,-5),halfSize,radius,unused);
                float shadow = exp(-max(sd,0)*.23)*i.finish.z*(1-coverage);
                float alpha = coverage + shadow;
                color = (color*coverage + fixed3(.15,.09,.06)*shadow) / max(alpha,.001);
                alpha *= i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(i.world,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha-.001);
                #endif
                return fixed4(color,alpha);
            }
            ENDCG
        }
    }
    Fallback "UI/Default"
}
