Shader "Custom/PointCloudGeom"
{
    Properties
    {
        _PointColor ("Point Color", Color) = (0.8, 0.8, 0.8, 0.8)
        _PointSize ("Point Size", Float) = 5.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            #pragma target 4.5

            #include "UnityCG.cginc"

            // Output data from vertex shader
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
            };

            // Point buffer that is filled from pointcloud renderer script
            StructuredBuffer<float3> _PointBuffer;
            // Defined in properties above
            fixed4 _PointColor;
            // Defined in properties above
            float _PointSize;

            v2f vert (uint vertexID : SV_VertexID)
            {
                v2f o;
                // Transform point pos to clip space. Use vertex ID to retrieve its position
                o.pos = UnityObjectToClipPos(float4(_PointBuffer[vertexID], 1.0));
                o.color = _PointColor;
                return o;
            }

            // Geometry shader. Creates a quad for every point position
            [maxvertexcount(4)]
            void geom(point v2f input[1], inout TriangleStream<v2f> triStream)
            {
                // Center of the quad (point position)
                float4 center = input[0].pos;

                // Compute quad size in clip space (-1.0 to 1.0, so its size is 2.0) 
                float2 pixelSize = float2(2.0 / _ScreenParams.x, 2.0 / _ScreenParams.y);
                float2 halfSize = (_PointSize * 0.5) * pixelSize;

                // Create the quad vertices
                v2f o;
                o.color = input[0].color;

                // The order is important. We create a triangle strip
                // Top-Left
                o.pos = center + float4(-halfSize.x, halfSize.y, 0, 0);
                triStream.Append(o);
                
                // Bottom-Left
                o.pos = center + float4(-halfSize.x, -halfSize.y, 0, 0);
                triStream.Append(o);
                
                // Top-Right
                o.pos = center + float4(halfSize.x, halfSize.y, 0, 0);
                triStream.Append(o);
                
                // Bottom-Right
                o.pos = center + float4(halfSize.x, -halfSize.y, 0, 0);
                triStream.Append(o);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return i.color;
            }
            ENDCG
        }
    }
}
