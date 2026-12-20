// Filter "2-bit": 4 warna hijau ala konsol genggam jadul (sama dengan opsi Warna di demo web)
Shader "Hidden/LOTB/TwoBit"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float l = dot(c.rgb, float3(0.3, 0.59, 0.11));
                int k = (int)clamp(floor(l * 4.0), 0.0, 3.0);
                float3 pal[4] = { float3(0.12, 0.17, 0.14), float3(0.31, 0.42, 0.29), float3(0.66, 0.73, 0.54), float3(0.93, 0.95, 0.82) };
                return fixed4(pal[k], 1);
            }
            ENDCG
        }
    }
}
