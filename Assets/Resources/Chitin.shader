Shader "Evolution/Chitin" {
 Properties { _Grain ("Surface", 2D) = "gray" {} }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _Grain;
 float4 _Star, _Focus;
 struct Out {
    float4 pos : SV_POSITION;
    half4 tint : COLOR;
    float2 uv : TEXCOORD0;
    half2 kind : TEXCOORD1;
 };
 Out vert(appdata_full v) {
    Out o;
    float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
    float kind=v.texcoord.x;
    float w=v.texcoord.y;
    if(kind==3) {
        world.x+=w*.085*sin(world.z*1.4+world.x+_Time.y*1.85);
        // Keep tall fronds from obscuring the controlled creature.
        float2 delta=world.xz-_Focus.xz;
        world.y-=w*(1-smoothstep(.35,2.1,length(delta)))*max(0,world.y-_Focus.y-.16);
    }
    o.pos=mul(UNITY_MATRIX_VP,float4(world,1));
    float3 n=UnityObjectToWorldNormal(v.normal);
    float3 eye=UNITY_MATRIX_V[2].xyz;
    float3 sun=normalize(_Star.xyz);
    float d=dot(n,sun);
    float edge=1-saturate(dot(eye,n));
    float band=.22+.4*smoothstep(-.1,.08,d)+.38*smoothstep(.57,.74,d);
    float3 fill=lerp(float3(.29,.38,.54),float3(.43,.48,.56),_Star.w);
    float3 light=fill+band*lerp(float3(.19,.21,.31),float3(.76,.67,.55),_Star.w);
    float3 rgb=v.color.rgb*light;
    if(kind==4){
        float gloss=smoothstep(.88,.96,dot(n,normalize(sun+eye)));
        rgb=rgb*(1-.46*smoothstep(.65,.94,edge))+.19*gloss*_Star.w;
        rgb+=float3(.07,.18,.21)*edge*edge*saturate(n.y+.35);
    }
    if(kind==1) rgb=v.color.rgb*(fill+float3(.65,.61,.52)*(_Star.w*.78+.23)*saturate(d+.2));
    o.tint=half4(lerp(rgb,v.color.rgb*1.12,v.color.a),1);
    o.uv=world.xz*.125;
    o.kind=half2(kind,w);
    return o;
 }
 fixed4 frag(Out i):SV_Target {
    half3 rgb=i.tint.rgb;
    if(abs(i.kind.x-1)<.25){
        half2 pigment=tex2D(_Grain,i.uv).rg;
        rgb*=.86+.13*floor(pigment.r*2.99)+.12* pigment.g;
    }
    if(abs(i.kind.x-2)<.25){
        half ripple=tex2D(_Grain,i.uv*1.7+float2(.03,-.05)*_Time.y).r;
        half foam=smoothstep(.84,.9,i.kind.y+.08*ripple);
        rgb+=float3(.19,.32,.28)*(foam+.4*smoothstep(.78,.88,ripple));
    }
    return fixed4(rgb,1);
 }
 ENDCG
 }
 }
}
