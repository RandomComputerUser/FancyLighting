float2 Center;
float InnerRadius;
float OuterRadius;
int HalfVaneCount;
float HalfVaneThickness;
float VaneAngle;
float AngleOffset;

#define PI 3.1415926535897932

/* Helper functions *********************************************************************/

float TukeyWindow(float x, float begin)
{
    return x <= begin ? 1.0 : 0.5 + 0.5 * cos(PI * ((x - begin) / (1.0 - begin)));
}

/* Vertex shaders ***********************************************************************/

void Blit_VS(
    float4 position : POSITION0,
    inout float2 texCoord : TEXCOORD0,
    out float4 screenPos : SV_Position
)
{
    screenPos = position;
}

/* Pixel shaders ************************************************************************/

float4 ApertureShape_PS(float4 screenPos : SV_Position) : COLOR0
{
    float2 position = screenPos.xy - Center;
    float radius = length(position);
    
    float t = saturate(
        abs(radius - 0.5 * (InnerRadius + OuterRadius)) / (0.5 * (OuterRadius - InnerRadius))
    );
    float level = TukeyWindow(t, 0.5);
    level *= saturate(radius - InnerRadius + 0.5);

    for (int vane = 0; vane < HalfVaneCount; ++vane)
    {
        float angle = AngleOffset + vane * VaneAngle;
        float rotatedY = dot(
            position,
            float2(-sin(angle), cos(angle))
        );
        level *= saturate(abs(rotatedY) - HalfVaneThickness);
    }
    
    return float4(level.xxx, 1.0);
}

/* Techniques ***************************************************************************/

technique ApertureShape
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 Blit_VS();
        PixelShader = compile ps_3_0 ApertureShape_PS();
    }
}
