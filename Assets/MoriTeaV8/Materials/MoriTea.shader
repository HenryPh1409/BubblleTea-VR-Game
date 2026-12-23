Shader "MoriTeaV8/Handpainted" {
 Properties {
  _Tint ("Tint", Color) = (1,1,1,1)
  _Focus ("Station focus", Range(0,1)) = 0
 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct appdata_mori {
    float4 vertex:POSITION;
    fixed4 color:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct output_mori {
    float4 vertex:SV_POSITION;
    fixed4 color:COLOR0;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   fixed4 _Tint; half _Focus; float _MoriV8District;
   output_mori vert(appdata_mori v) {
    output_mori o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(output_mori,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.vertex=UnityObjectToClipPos(v.vertex);
    half3 c=lerp(v.color.rgb,half3(1.0,0.75,0.25),_Focus*0.28);
    float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(_MoriV8District>.5 && (w.z>1.79 || w.z< -2.42 || abs(w.x)>2.97)){
      if(_MoriV8District>1.5){
        c=lerp(c,half3(.21,.13,.40)+.33*c,.45);
        if(w.z< -2.5)c*=half3(.68,.52,.89);
      }else{
        c*=half3(.84,1.,.94);
        if(w.z< -2.5)c=lerp(c,half3(.60,.91,.76),.25);
      }
    }
    #ifndef UNITY_COLORSPACE_GAMMA
     c=GammaToLinearSpace(c);
    #endif
    o.color=fixed4(c,1.0)*_Tint;
    return o;
   }
   fixed4 frag(output_mori i):SV_Target { return i.color; }
   ENDCG
  }
 }
 Fallback Off
}
