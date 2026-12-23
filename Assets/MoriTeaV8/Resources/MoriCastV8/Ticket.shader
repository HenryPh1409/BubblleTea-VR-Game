Shader "MoriTeaV8/TicketStereo" {
 Properties { [PerRendererData] _MainTex ("Font", 2D) = "white" {} }
 SubShader {
  Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct In {float4 p:POSITION; fixed4 c:COLOR;float2 uv:TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Out {float4 p:SV_POSITION;fixed4 c:COLOR;float2 uv:TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   sampler2D _MainTex;
   Out vert(In v){
    Out o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(Out,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.p=UnityObjectToClipPos(v.p);o.c=v.c;o.uv=v.uv;return o;
   }
   fixed4 frag(Out i):SV_Target{
    fixed4 c=i.c;c.a*=tex2D(_MainTex,i.uv).a;return c;
   }
   ENDCG
  }
 }
}
