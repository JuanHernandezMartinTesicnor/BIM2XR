Shader "Custom/PointCloud"
{
    Properties
    {
        _PointColor ("Point Color", Color) = (0.8, 0.8, 0.8, 0.8)
        _PointSize ("Point Size", Float) = 5.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            // Vertex shader input
            struct appdata
            {
                uint vertexID : SV_VertexID;
            };

            // Vertex shader output / Fragment shader input
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float pointSize : PSIZE;
            };

            // All buffer values are filled from a C# companion script
            StructuredBuffer<float3> _PointBuffer;
            fixed4 _PointColor;
            float _PointSize;

            v2f vert (appdata v)
            {
                v2f o;
                
                // get point position
                float3 pos = _PointBuffer[v.vertexID];

                // Transform position to clip space
                o.pos = UnityObjectToClipPos(float4(pos, 1.0));
                o.color = _PointColor;
                o.pointSize = _PointSize;

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return i.color;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
