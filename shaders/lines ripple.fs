/*{
    "NAME": "Overlapping Random Lines",
    "CREDIT": "Gemini",
    "DESCRIPTION": "Independently moving lines that can pass through each other.",
    "INPUTS": [
        {
            "NAME": "lineCount",
            "TYPE": "float",
            "MIN": 1.0,
            "MAX": 30.0,
            "DEFAULT": 12.0
        },
        {
            "NAME": "driftSpeed",
            "TYPE": "float",
            "MIN": 0.0,
            "MAX": 1.0,
            "DEFAULT": 0.3
        },
        {
            "NAME": "maxWidth",
            "TYPE": "float",
            "MIN": 0.01,
            "MAX": 0.2,
            "DEFAULT": 0.05
        }
    ]
}*/

float rand(float n) {
    return fract(sin(n) * 43758.5453123);
}

void main() {
    vec2 uv = isf_FragNormCoord.xy;
    vec3 finalRGB = vec3(0.0);
    
    // Loop through the number of lines
    // Using a fixed high limit for the loop, but using lineCount to control logic
    for (int i = 0; i < 30; i++) {
        if (float(i) >= lineCount) break;
        
        float index = float(i);
        
        // 1. Movement: Calculate a center X position that drifts over time
        // Each line gets a unique speed and direction based on its index
        float movement = sin(TIME * driftSpeed + rand(index) * 10.0) * 0.5 + 0.5;
        
        // 2. Width: Randomly resize the width over time
        float currentWidth = maxWidth * (0.2 + 0.8 * rand(index + 7.4) * abs(sin(TIME * 0.5 + index)));
        
        // 3. Shape: Calculate the distance from the pixel to the center of this specific line
        float dist = abs(uv.x - movement);
        
        // Create the line mask with a soft edge for smoother overlapping
        float lineMask = smoothstep(currentWidth, currentWidth - 0.005, dist);
        
        // 4. Color: Unique color for each line that fades over time
        vec3 lineCol = 0.5 + 0.5 * cos(TIME * 0.2 + vec3(0, 2, 4) + index * 1.5);
        
        // 5. Blending: Add the color to the buffer
        // Using "Additive" blending so they brighten where they overlap
        finalRGB += lineCol * lineMask;
    }
    
    gl_FragColor = vec4(finalRGB, 1.0);
}