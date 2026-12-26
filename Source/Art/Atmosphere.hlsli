// Trilinear value noise in a moving volume. Coordinates measured in screen heights.
float airNoise(float3 u){
    float3 cell=floor(u),f=frac(u);
    f=f*f*(3-2*f);
    float2 xy=cell.xy+cell.z*float2(37,17)+f.xy;
    float2 v=backgroundTex.SampleLevel(repeatSamp,(xy+.5)/256.,0).rg;
    return lerp(v.x,v.y,f.z);
}
float cumulus(float3 u){
    float h=.51*airNoise(u);
    u=u.yzx*2.08+13.8;
    h+=.26*airNoise(u);
    u=u.yzx*2.13+7.13;
    h+=.135*airNoise(u);
    h+=.067*airNoise(u*2.19)+.034*airNoise(u*4.51);
    return h;
}
// Local solar extinction at two different length scales.
float sunlightThrough(float3 q,float3 light,float local){
    float3 s=q+light*.23;
    float close=.64*airNoise(s)+.36*airNoise(s.yzx*2.08+13.8);
    float far=airNoise(q+light*1.14);
    return saturate(.47+2.6*(local-close)+.41*(.5-far));
}
float interleave(float2 uv){
    return frac(52.982*frac(dot(floor(uv*frame.xy),float2(.06711056,.00583715))));
}
