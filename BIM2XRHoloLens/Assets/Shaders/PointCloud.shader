Shader "Custom/PointCloud_GS_SPI"
{
    Properties
    {
        _PointColor ("Point Color", Color) = (0.8, 0.8, 0.8, 0.8)
        _PointSize ("Point Size", Float) = 0.05 // Ajustado a metros para HL2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            #pragma multi_compile_instancing
            
            // Requerido para Single Pass Instanced
            #include "UnityCG.cginc"

            StructuredBuffer<float3> _PointBuffer;
            float4 _PointColor;
            float _PointSize;

            struct appdata
            {
                uint vertexID : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID // 1. ID de instancia para SPI
            };

            struct v2g
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO // 2. Macro para pasar datos estéreo al GS
            };

            struct g2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
                float4 col : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO // 3. Macro para pasar datos estéreo al Frag
            };

            //------------------------------------------
            // VERTEX SHADER
            //------------------------------------------
            v2g vert(appdata v)
            {
                v2g o;
                
                // 4. Configurar instancia y salida estéreo
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 localPos = _PointBuffer[v.vertexID];
                float3 wp = mul(unity_ObjectToWorld, float4(localPos, 1)).xyz;

                o.pos = UnityWorldToClipPos(wp); // Nota: Esto se recalculará en el GS
                o.worldPos = wp;
                
                return o;
            }

            //------------------------------------------
            // GEOMETRY SHADER
            //------------------------------------------
            [maxvertexcount(6)]
            void geom(point v2g IN[1], inout TriangleStream<g2f> triStream)
            {
                // 5. Recuperar el índice estéreo del input
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN[0]);

                float3 wp = IN[0].worldPos;
                float4 cp = UnityWorldToClipPos(wp);

                // Cálculo del tamaño del quad
                // Nota: En HL2, _ScreenParams puede variar por ojo, pero esto suele ser suficiente
                float2 pixelSize = float2(_PointSize, _PointSize);
                float2 dx = float2(pixelSize.x / _ScreenParams.x, 0);
                float2 dy = float2(0, pixelSize.y / _ScreenParams.y);

                dx *= cp.w;
                dy *= cp.w;

                float2 offsets[4] = {
                    -dx - dy,
                    +dx - dy,
                    +dx + dy,
                    -dx + dy
                };

                float2 uvs[4] = {
                    float2(0,0), float2(1,0), float2(1,1), float2(0,1)
                };

                int id[6] = { 0, 1, 2, 0, 2, 3 };

                g2f OUT;
                
                // 6. Importante: Inicializar la salida estéreo para los nuevos vértices
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                [unroll]
                for (int i = 0; i < 6; i++)
                {
                    OUT.pos = cp;
                    OUT.pos.xy += offsets[id[i]];
                    OUT.uv = uvs[id[i]];
                    OUT.col = _PointColor;
                    
                    // Aseguramos que el Render Target Array Index se pase
                    UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(IN[0], OUT); 
                    
                    triStream.Append(OUT);
                }
            }

            //------------------------------------------
            // FRAGMENT SHADER
            //------------------------------------------
            float4 frag(g2f IN) : SV_Target
            {
                // 7. Configuración final en el fragment shader
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float2 centered = 2.0 * IN.uv - 1.0;
                if (dot(centered, centered) > 1.0) // "abs" no es necesario con dot product
                    discard;

                return IN.col;
            }

            ENDCG
        }
    }
}