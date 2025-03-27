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
            // Usamos el shader de vértices y fragmentos
            CGPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            // Estructura de entrada para cada punto
            struct appdata
            {
                uint vertexID : SV_VertexID;
                uint instanceID : SV_InstanceID;
            };

            // Datos de salida del vértice
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float pointSize : PSIZE;
            };

            // Buffer de puntos que se llena desde el script
            StructuredBuffer<float3> _PointBuffer;
            fixed4 _PointColor;
            float _PointSize;

            v2f vert (appdata v)
            {
                v2f o;
                // Inicializamos el ID de la instancia
                UNITY_SETUP_INSTANCE_ID(v);
                // En Single Pass Instanced se emite una instancia para cada ojo
                // Calculamos el indice en el array dividiendo el instanceID entre 2
                uint pointIndex = v.instanceID / 2;
                // Obtenemos la posición del punto 
                float3 pos = _PointBuffer[pointIndex];

                // Transformar la posición a clip space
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
