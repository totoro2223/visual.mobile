/*{
  "DESCRIPTION": "Falling Dots with Fade Trail",
  "CREDIT": "vdmo",
  "ISFVSN": "2.0",
  "CATEGORIES": [
    "Particle"
  ],
  "INPUTS": [
    {
      "NAME": "dotColor",
      "TYPE": "color",
      "DEFAULT": [
        1.0,
        1.0,
        1.0,
        1.0
      ]
    },
    {
      "NAME": "dotSpeed",
      "TYPE": "float",
      "DEFAULT": 0.5,
      "MIN": 0.0,
      "MAX": 2.0
    },
    {
      "NAME": "dotDensity",
      "TYPE": "float",
      "DEFAULT": 0.01,
      "MIN": 0.001,
      "MAX": 0.1
    }
  ]
}*/

float random(vec2 st) {
    return fract(sin(dot(st.xy, vec2(12.9898, 1.233))) * 0.1);
}

void main() {
    vec2 uv = gl_FragCoord.xy / RENDERSIZE.xy;
    vec2 pixel = 1.0 / RENDERSIZE.xy;
    vec4 color = vec4(0.0);
    
    float time = TIME * dotSpeed;
    
    for (float i = 0.0; i < 10.0; i++) {
        vec2 pos = vec2(uv.x + random(vec2(i, time)) * 0.4, uv.y + i * 0.1 - time);
        if (random(pos) < dotDensity) {
            color += vec4(dotColor.rgb, dotColor.a * (1.0 - i * 0.1));
        }
    }
    
    gl_FragColor = color;
}