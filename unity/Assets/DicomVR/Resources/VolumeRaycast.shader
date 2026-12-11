// Volume ray casting: front-to-back compositing, early ray termination and empty-space skipping with the
// leaves of the min-max octree.
Shader "DicomVR/VolumeRaycast"
{
    Properties
    {
        _Volume ("HU volume", 3D) = "" {}
        _Occupancy ("Octree leaves", 3D) = "" {}
        _Transfer ("Transfer function", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Front
        ZTest Always
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #include "UnityCG.cginc"

            sampler3D _Volume;
            sampler3D _Occupancy;
            sampler2D _Transfer;
            float4 _Dims;      // voxels along the x, y and z of the cube
            float4 _SizeMm;    // millimetres along the x, y and z of the cube
            float4 _Leaves;    // octree leaves along the texture axes
            float4 _LeafScale; // volume texture coordinates to leaf texture coordinates
            float4 _CutPlane;  // hides the points of the cube where dot(n, p) > w
            float _StepVoxels;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 object : TEXCOORD0;
                float4 screen : TEXCOORD1;
                float eye : TEXCOORD2;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.object = v.vertex.xyz;
                o.screen = ComputeScreenPos(o.pos);
                o.eye = -UnityObjectToViewPos(v.vertex).z;
                return o;
            }

            float3 ToTexture(float3 p) { return p.xzy + 0.5; }

            float Hu01(float3 uvw) { return tex3Dlod(_Volume, float4(uvw, 0)).r; }

            float4 frag(v2f i) : SV_Target
            {
                float3 origin = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
                float3 toBack = i.object - origin;
                float backDistance = length(toBack);
                float3 dir = toBack / backDistance;
                float3 inv = 1.0 / (abs(dir) < 1e-6 ? 1e-6 : dir);
                float3 a = (-0.5 - origin) * inv;
                float3 b = (0.5 - origin) * inv;
                float3 lo = min(a, b);
                float3 hi = max(a, b);
                float t = max(max(lo.x, lo.y), max(lo.z, 0));
                float far = min(hi.x, min(hi.y, hi.z));

                // Opaque objects, such as the needle, stop the ray.
                float raw = SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen));
                far = min(far, backDistance * LinearEyeDepth(raw) / i.eye);

                float stepT = _StepVoxels / length(dir * _Dims.xyz);
                float2 pixel = i.pos.xy;
                t += stepT * frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));

                float3 dirTex = dir.xzy;
                float3 texel = 1.0 / _Dims.xzy;
                float3 sizeTex = _SizeMm.xzy;
                float3 viewMm = normalize(dir.xzy * sizeTex);
                float4 sum = 0;

                [loop]
                for (int n = 0; n < 900 && t < far; n++)
                {
                    float3 p = origin + dir * t;
                    float3 uvw = ToTexture(p);

                    float3 leaf = uvw * _LeafScale.xyz * _Leaves.xyz;
                    float3 cell = floor(leaf);
                    if (tex3Dlod(_Occupancy, float4((cell + 0.5) / _Leaves.xyz, 0)).r < 0.5)
                    {
                        float3 speed = dirTex * _LeafScale.xyz * _Leaves.xyz;
                        float3 leave = (cell + step(0, speed) - leaf) / (abs(speed) < 1e-6 ? 1e-6 : speed);
                        leave = abs(speed) < 1e-6 ? 1e6 : leave;
                        t += max(stepT, min(leave.x, min(leave.y, leave.z)) + stepT * 0.1);
                        continue;
                    }

                    if (dot(_CutPlane.xyz, p) <= _CutPlane.w)
                    {
                        float4 c = tex2Dlod(_Transfer, float4(Hu01(uvw), 0.5, 0, 0));
                        if (c.a > 0.002)
                        {
                            float3 g = float3(
                                Hu01(uvw + float3(texel.x, 0, 0)) - Hu01(uvw - float3(texel.x, 0, 0)),
                                Hu01(uvw + float3(0, texel.y, 0)) - Hu01(uvw - float3(0, texel.y, 0)),
                                Hu01(uvw + float3(0, 0, texel.z)) - Hu01(uvw - float3(0, 0, texel.z)));
                            float size = length(g);
                            float3 normal = g / (texel * sizeTex);
                            float facing = abs(dot(normalize(normal + 1e-7), viewMm));
                            float light = lerp(0.85, 0.3 + 0.75 * facing, saturate(size * 25));
                            float alpha = 1 - pow(saturate(1 - c.a), _StepVoxels);
                            sum.rgb += (1 - sum.a) * alpha * c.rgb * light;
                            sum.a += (1 - sum.a) * alpha;
                            if (sum.a > 0.97)
                            {
                                break;
                            }
                        }
                    }

                    t += stepT;
                }

                return sum;
            }
            ENDCG
        }
    }
}
