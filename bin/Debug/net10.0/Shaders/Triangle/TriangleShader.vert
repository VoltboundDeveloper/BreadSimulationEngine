#version 450

layout(binding = 0) uniform UniformBufferObject
{
    mat4 model;
    mat4 view;
    mat4 proj;
} ubo;

layout(location = 0) in vec3 inPosition;
layout(location = 1) in vec3 inColor;
layout(location = 2) in vec2 inTexCoord;

layout(location = 0) out vec3 fragColor;
layout(location = 1) out vec2 fragTexCoord;

void main()
{
    vec4 worldPos =ubo.model * vec4(inPosition, 1.0);
    vec4 viewPos = ubo.view * worldPos;

    gl_Position = ubo.proj * viewPos;
    fragColor = inColor;
    fragTexCoord = inTexCoord;

    float pointScale = 2.0;
    float pointSize = 100.0 / max(0.1, -viewPos.z);
    gl_PointSize = clamp(pointSize, 1.0, 150.0) * pointScale;
}
