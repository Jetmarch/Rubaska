#if OPENGL
#define SV_POSITION POSITION
#define VS_SHADERMODEL vs_3_0
#define PS_SHADERMODEL ps_3_0
#else
#define VS_SHADERMODEL vs_4_0_level_9_3
#define PS_SHADERMODEL ps_4_0_level_9_3
#endif

#define MAX_POINT_LIGHTS 8

float4x4 WorldViewProj;
float4x4 World;
float3 CameraPosition;
float4 DiffuseTint = float4(1, 1, 1, 1);

float AlphaClip = 0.0;
float3 AmbientColor = float3(0.35, 0.38, 0.47);
float3 SunDirection = float3(0.3, 0.8, 0.5);
float3 SunColor = float3(1.0, 0.94, 0.86);

float4 PointLightPositions[MAX_POINT_LIGHTS];
float4 PointLightColors[MAX_POINT_LIGHTS];

Texture2D SceneTexture;
sampler2D SceneSampler : register(s0)
{
    Texture = <SceneTexture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

struct MeshVertexIn
{
    float3 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 TexCoord : TEXCOORD0;
};

struct MeshVertexOut
{
    float4 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
    float3 WorldPos : TEXCOORD1;
    float3 Normal : TEXCOORD2;
};

MeshVertexOut MeshVS(MeshVertexIn input)
{
    MeshVertexOut output;
    float4 worldPos = mul(float4(input.Position, 1.0), World);
    output.Position = mul(float4(input.Position, 1.0), WorldViewProj);
    output.TexCoord = input.TexCoord;
    output.WorldPos = worldPos.xyz;
    output.Normal = normalize(mul(input.Normal, (float3x3)World));
    return output;
}

float3 ComputePointLights(float3 worldPos, float3 normal)
{
    float3 sum = float3(0, 0, 0);
    for (int i = 0; i < MAX_POINT_LIGHTS; i++)
    {
        float radius = PointLightPositions[i].w;
        float3 delta = PointLightPositions[i].xyz - worldPos;
        float dist = length(delta);
        float atten = saturate(1.0 - dist / max(radius, 0.001));
        float3 dir = dist > 0.001 ? delta / dist : float3(0, 1, 0);
        float diff = max(dot(normal, dir), 0.0) * 0.7 + 0.3;
        sum += PointLightColors[i].rgb * (atten * atten * diff);
    }
    return sum;
}

float4 MeshPS(MeshVertexOut input) : COLOR0
{
    float4 tex = tex2D(SceneSampler, input.TexCoord) * DiffuseTint;
    float3 n = normalize(input.Normal);
    float3 light = AmbientColor + SunColor * max(dot(n, SunDirection), 0.0);
    light += ComputePointLights(input.WorldPos, n);
    return float4(tex.rgb * light, tex.a);
}

technique LitMesh
{
    pass Pass1
    {
        VertexShader = compile VS_SHADERMODEL MeshVS();
        PixelShader = compile PS_SHADERMODEL MeshPS();
    }
}

struct SpriteVertexIn
{
    float3 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
    float4 Color : COLOR0;
};

struct SpriteVertexOut
{
    float4 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
    float3 WorldPos : TEXCOORD1;
    float4 Color : COLOR0;
};

SpriteVertexOut SpriteVS(SpriteVertexIn input)
{
    SpriteVertexOut output;
    output.Position = mul(float4(input.Position, 1.0), WorldViewProj);
    output.TexCoord = input.TexCoord;
    output.WorldPos = input.Position;
    output.Color = input.Color;
    return output;
}

float4 BillboardPS(SpriteVertexOut input) : COLOR0
{
    float4 tex = tex2D(SceneSampler, input.TexCoord) * input.Color;
    if (tex.a < AlphaClip)
        discard;

    float3 upNormal = float3(0, 1, 0);
    float3 light = AmbientColor + SunColor * 0.65 + ComputePointLights(input.WorldPos, upNormal);
    float3 lit = tex.rgb * (0.55 + 0.45 * light);
    return float4(lit, tex.a);
}

float4 DecalPS(SpriteVertexOut input) : COLOR0
{
    return tex2D(SceneSampler, input.TexCoord) * input.Color;
}

technique Billboard
{
    pass Pass1
    {
        VertexShader = compile VS_SHADERMODEL SpriteVS();
        PixelShader = compile PS_SHADERMODEL BillboardPS();
    }
}

technique GroundDecal
{
    pass Pass1
    {
        VertexShader = compile VS_SHADERMODEL SpriteVS();
        PixelShader = compile PS_SHADERMODEL DecalPS();
    }
}
