// Needle, marks and measurement: always visible on top of the volume.
Shader "DicomVR/Overlay"
{
    Properties { _Color ("Color", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Transparent+10" }
        Cull Back
        ZTest Always
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            struct v2f { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float3 view : TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = WorldSpaceViewDir(v.vertex);
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float f = abs(dot(normalize(i.normal), normalize(i.view)));
                return float4(_Color.rgb * (0.35 + 0.65 * f), 1);
            }
            ENDCG
        }
    }
}
