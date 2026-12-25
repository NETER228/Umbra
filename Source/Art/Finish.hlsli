float4 ps(float4 sv:SV_Position):SV_Target {
    float2 uv=sv.xy/frame.xy;
    float3 col=art(pos(uv),uv);
    #ifdef COMPOSITING
    float grain=0.;
    #else
    float grain=frac(52.982*frac(dot(sv.xy,float2(.06711056,.00583715))))-.5;
    #endif
    #ifndef OUTPUT_MASK
    #define OUTPUT_MASK 1.
    #endif
    return float4(saturate(col*tune.y+grain*.006),OUTPUT_MASK);
}
