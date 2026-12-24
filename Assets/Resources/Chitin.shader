Shader "Evolution/Chitin" {
 SubShader {
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Star;
 struct Out { float4 pos:SV_POSITION; fixed4 tint:COLOR; };
 Out vert(appdata_full v) {
    Out o;
    o.pos=UnityObjectToClipPos(v.vertex);
    float3 n=UnityObjectToWorldNormal(v.normal);
    float3 eye=normalize(UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,v.vertex).xyz));
    float diffuse=saturate(dot(n,_Star.xyz));
    float edge=pow(1-saturate(dot(eye,n)),3);
    float shine=pow(saturate(dot(n,normalize(eye+_Star.xyz))),20);
    float3 rgb=v.color.rgb*(float3(.27,.34,.49)+_Star.w*(.2+.78*diffuse))+edge*float3(.06,.18,.21)+shine*.14*_Star.w;
    o.tint=fixed4(lerp(rgb,v.color.rgb*1.35,v.color.a),1);
    return o;
 }
 fixed4 frag(Out i):SV_Target {return i.tint;}
 ENDCG
 }
 }
}
