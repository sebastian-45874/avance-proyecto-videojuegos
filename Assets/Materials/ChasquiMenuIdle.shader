Shader "Chasqui/Menu Idle"
{
    Properties
    {
        [PerRendererData] _MainTex ("Portada", 2D) = "white" {}
        _MenuTime ("Tiempo", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _MenuTime;
            static const float2 ArtworkSize = float2(1672, 941);

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Interpolator
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Interpolator vert(Vertex input)
            {
                Interpolator output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                return output;
            }

            float Region(float2 pixel, float2 center, float2 radius)
            {
                return 1.0 - smoothstep(0.1, 1.0, length((pixel - center) / radius));
            }

            float Blink(float2 pixel, float2 center, float amount)
            {
                return (pixel.y - center.y) * amount * Region(pixel, center, float2(17, 13));
            }

            float Ember(float2 pixel, float2 center, float2 size, float phase)
            {
                float flicker = sin(_MenuTime * 6.5 + phase) * .62 + sin(_MenuTime * 11.9 + phase * 2.0) * .38;
                return Region(pixel, center, size) * flicker;
            }

            fixed4 frag(Interpolator input) : SV_Target
            {
                float2 pixel = float2(input.uv.x, 1.0 - input.uv.y) * ArtworkSize;
                float dust = Region(pixel, float2(1061, 615), float2(57, 38));
                float scarf = Region(pixel, float2(570, 452), float2(110, 77)) * smoothstep(392.0, 420.0, pixel.y);
                float ribbon = Region(pixel, float2(652, 293), float2(76, 65));
                float breath = Region(pixel, float2(812, 410), float2(100, 69));
                float blink = 1.0 - smoothstep(0.0, 0.10, abs(fmod(_MenuTime, 4.6) - 3.4));
                float2 offset;
                offset.x = sin(_MenuTime * 1.35 + pixel.y * 0.07) * dust * 4.0;
                offset.y = sin(_MenuTime * 2.5 + pixel.x * 0.04) * scarf * 5.5;
                offset.y += sin(_MenuTime * 2.8 + pixel.x * .035) * ribbon * 3.5;
                offset.y += sin(_MenuTime * 1.8) * breath * 1.35;
                offset.y += Blink(pixel, float2(835, 267), blink * 2.4);
                offset.y += Blink(pixel, float2(884, 279), blink * 2.4);
                float2 sampleUv = input.uv + float2(offset.x, -offset.y) / ArtworkSize;
                fixed4 artwork = tex2D(_MainTex, sampleUv);
                float light = Ember(pixel, float2(1618, 403), float2(35, 30), .4) * .23;
                light += Ember(pixel, float2(1310, 290), float2(63, 57), 1.6) * .20;
                light += Ember(pixel, float2(1455, 716), float2(44, 51), 3.4) * .12;
                float warm = smoothstep(.08, .46, artwork.r - artwork.b);
                artwork.rgb += float3(1.0, .62, .27) * light * warm;
                return artwork;
            }
            ENDCG
        }
    }
}
