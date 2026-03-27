
#include <HLSLSupport.cginc>

void SampleNormalArray_float(
UnityTexture2DArray TexArray,
SamplerState Sampler,
float2 UV,
float Index,
out float3 NormalTS)
{
    // 采样纹理数组
    float4 packedNormal = TexArray.Sample(Sampler, float3(UV, Index));

    NormalTS = UnpackNormal(packedNormal);
    /*
    // 如果使用Direct3D风格纹理且需要Y反转
    #if UNITY_UV_STARTS_AT_TOP
    NormalTS.y *= -1;
    #endif*/
}

// 添加半精度版本以兼容移动平台
void SampleNormalArray_half(
    UnityTexture2DArray TexArray,
    SamplerState Sampler,
    float2 UV,
    half Index,
    out half3 NormalTS)
{
    half4 packedNormal = TexArray.Sample(Sampler, float3(UV, Index));

    
    NormalTS = UnpackNormal(packedNormal);
    /*
    #if UNITY_UV_STARTS_AT_TOP
    NormalTS.y *= -1;
    #endif*/
}

void SampleTexArrayLod_half(
UnityTexture2DArray TexArray,
SamplerState Sampler,
float2 UV,
half Index,
half Lod,
out half4 RGBA)
{
    // 采样纹理数组
    RGBA = TexArray.SampleLevel(Sampler, float3(UV, Index),Lod);
}

void SampleTexArrayLod_float(
UnityTexture2DArray TexArray,
SamplerState Sampler,
float2 UV,
float Index,
half Lod,
out float4 RGBA)
{
    // 采样纹理数组
    RGBA = TexArray.SampleLevel(Sampler, float3(UV, Index),Lod);
}

void SampleTexArray_half(
UnityTexture2DArray TexArray,
UnitySamplerState Sampler,
float2 UV,
half Index,
out half4 RGBA)
{
    // 采样纹理数组
    RGBA = TexArray.Sample(Sampler, float3(UV, Index));
}

void SampleTexArray_float(
UnityTexture2DArray TexArray,
UnitySamplerState Sampler,
float2 UV,
float Index,
out float4 RGBA)
{
    // 采样纹理数组
    RGBA = TexArray.Sample(Sampler, float3(UV, Index));
}

