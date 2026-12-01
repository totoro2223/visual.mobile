/*{
  "CREDIT": "Gemini",
  "DESCRIPTION": "Minimalist intersecting lines",
  "CATEGORIES": ["Generator"],
  "INPUTS": [
    {
      "NAME": "speed",
      "TYPE": "float",
      "DEFAULT": 0.3,
      "MIN": 0.0,
      "MAX": 2.0
    },
    {
      "NAME": "lineScale",
      "TYPE": "float",
      "DEFAULT": 1.0,
      "MIN": 0.1,
      "MAX": 5.0
    },
    {
      "NAME": "lineDensity",
      "TYPE": "float",
      "DEFAULT": 15.0,
      "MIN": 1.0,
      "MAX": 30.0
    },
    {
      "NAME": "lineColor",
      "TYPE": "color",
      "DEFAULT": [0.05, 0.05, 0.05, 1.0]
    },
    {
      "NAME": "bgColor",
      "TYPE": "color",
      "DEFAULT": [0.96, 0.95, 0.93, 1.0]
    }
  ]
}*/

float hash(float n) {
    return fract(sin(n) * 43758.5453123);
}

float linePattern(float p, float t, float scale, float density) {
    float widthBase = 0.005 * scale;
    float lines = 0.0;
    
    for (int i = 1; i <= 30; i++) {
        float fi = float(i);
        if (fi > density) {
            break;
        }
        
        float pos = hash(fi * 13.0) * 15.0; 
        float spd = (hash(fi * 17.0) - 0.5) * 2.0 * t; 
        float w = widthBase * (0.5 + hash(fi * 19.0) * 5.0); 
        
        // Ensure positive modulo for strict GLSL compatibility
        float offset = p + spd + pos;
        float modVal = offset - 15.0 * floor(offset / 15.0);
        float d = abs(modVal - 7.5);
        
        lines += smoothstep(w + 0.02, w, d);
    }
    
    return clamp(lines, 0.0, 1.0);
}

void main() {
    vec2 uv = isf_FragNormCoord;
    float aspect = RENDERSIZE.x / RENDERSIZE.y;
    vec2 p = uv;
    p.x *= aspect;
    
    p *= 8.0; 
    
    float t = TIME * speed;
    
    float vLines = linePattern(p.x, t, lineScale, lineDensity);
    float hLines = linePattern(p.y, t, lineScale, lineDensity);
    
    float lineAlpha = clamp(vLines + hLines, 0.0, 1.0);
    
    // Add subtle paper-like noise to background
    float noise = hash(uv.x * 123.0 + uv.y * 456.0) * 0.03;
    vec4 bg = bgColor - vec4(noise, noise, noise, 0.0);
    
    gl_FragColor = mix(bg, lineColor, lineAlpha);
}