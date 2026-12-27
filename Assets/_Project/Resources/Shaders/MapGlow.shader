// 地圖動態光效與背景飛車：頂點顏色已經乘好透明度；alpha 0 = 疊加發光，alpha 1 = 蓋住底圖。
// TEXCOORD0 是可見範圍（左、下、右、上，世界座標），範圍外不畫。
Shader "CyberInvasion/MapGlow"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Input
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float4 area : TEXCOORD0;
            };

            struct Output
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float4 area : TEXCOORD0;
                float2 world : TEXCOORD1;
            };

            Output vert(Input input)
            {
                Output output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.area = input.area;
                output.world = mul(unity_ObjectToWorld, input.vertex).xy;
                return output;
            }

            float4 frag(Output input) : SV_Target
            {
                float2 inside = step(input.area.xy, input.world) * step(input.world, input.area.zw);
                return input.color * inside.x * inside.y;
            }
            ENDCG
        }
    }
}
