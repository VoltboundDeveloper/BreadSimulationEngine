#version 450

layout(location = 0) in vec3 fragColor;

layout(location = 0) out vec4 outColor;

void main()
{
    vec2 coord =
        gl_PointCoord * 2.0 - 1.0;

    float distanceFromCenter =
        length(coord);

    if (distanceFromCenter > 1.0)
        discard;

    float alpha =
        1.0 - smoothstep(
            0.8,
            1.0,
            distanceFromCenter);

    outColor =
        vec4(fragColor, alpha);
}
