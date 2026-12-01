/*{
    "DESCRIPTION": "Ikeda-style monochrome data grid shader. Audio reactive via MadMapper float modulation. No audioFFT, no fwidth.",
    "CREDIT": "Modified from Stripe Grid Shader v3 into Data / Barcode / Glitch Grid",
    "ISFVSN": "2",
    "CATEGORIES": ["Generator", "Audio Reactive", "Glitch", "Data"],
    "INPUTS": [
        {
            "NAME": "audioBass",
            "TYPE": "float",
            "DEFAULT": 0.0,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Bass"
        },
        {
            "NAME": "audioMid",
            "TYPE": "float",
            "DEFAULT": 0.0,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Mid"
        },
        {
            "NAME": "audioHigh",
            "TYPE": "float",
            "DEFAULT": 0.0,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "High"
        },
        {
            "NAME": "gridCols",
            "TYPE": "float",
            "DEFAULT": 6.0,
            "MIN": 1.0,
            "MAX": 24.0,
            "LABEL": "Grid Columns"
        },
        {
            "NAME": "gridRows",
            "TYPE": "float",
            "DEFAULT": 4.0,
            "MIN": 1.0,
            "MAX": 16.0,
            "LABEL": "Grid Rows"
        },
        {
            "NAME": "baseFreq",
            "TYPE": "float",
            "DEFAULT": 28.0,
            "MIN": 2.0,
            "MAX": 160.0,
            "LABEL": "Base Barcode Density"
        },
        {
            "NAME": "freqVariation",
            "TYPE": "float",
            "DEFAULT": 0.7,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Cell Density Variation"
        },
        {
            "NAME": "bassReact",
            "TYPE": "float",
            "DEFAULT": 1.4,
            "MIN": 0.0,
            "MAX": 4.0,
            "LABEL": "Bass Reactivity"
        },
        {
            "NAME": "midReact",
            "TYPE": "float",
            "DEFAULT": 1.0,
            "MIN": 0.0,
            "MAX": 4.0,
            "LABEL": "Mid Reactivity"
        },
        {
            "NAME": "highReact",
            "TYPE": "float",
            "DEFAULT": 1.6,
            "MIN": 0.0,
            "MAX": 4.0,
            "LABEL": "High Reactivity"
        },
        {
            "NAME": "glitchAmount",
            "TYPE": "float",
            "DEFAULT": 0.18,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Glitch Amount"
        },
        {
            "NAME": "flickerAmount",
            "TYPE": "float",
            "DEFAULT": 0.35,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "High Flicker"
        },
        {
            "NAME": "scanlineAmount",
            "TYPE": "float",
            "DEFAULT": 0.45,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Scanline Amount"
        },
        {
            "NAME": "blockAmount",
            "TYPE": "float",
            "DEFAULT": 0.25,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Data Block Amount"
        },
        {
            "NAME": "gapSize",
            "TYPE": "float",
            "DEFAULT": 0.01,
            "MIN": 0.0,
            "MAX": 0.08,
            "LABEL": "Grid Gap Size"
        },
        {
            "NAME": "beatInvert",
            "TYPE": "float",
            "DEFAULT": 0.72,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Bass Invert Threshold"
        },
        {
            "NAME": "globalSpeed",
            "TYPE": "float",
            "DEFAULT": 1.0,
            "MIN": 0.0,
            "MAX": 6.0,
            "LABEL": "Global Speed"
        },
        {
            "NAME": "dirMix",
            "TYPE": "float",
            "DEFAULT": 0.65,
            "MIN": 0.0,
            "MAX": 1.0,
            "LABEL": "Vertical Barcode Mix"
        },
        {
            "NAME": "invertAll",
            "TYPE": "bool",
            "DEFAULT": false,
            "LABEL": "Invert All"
        }
    ]
}*/

// ----------------------------------------------------
// Hash functions
// ----------------------------------------------------
float h1(float n) {
    return fract(sin(n * 127.1) * 43758.5453123);
}

float h2(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

float h2s(vec2 p, float s) {
    return fract(sin(dot(p + s, vec2(269.5, 183.3))) * 43758.5453123);
}

// ----------------------------------------------------
// Anti-aliased hard barcode stripe
// fwidth() 제거 버전
// ----------------------------------------------------
float barcodeStripe(float coord, float freq, float offset, float duty) {
    float x = fract((coord + offset) * freq);

    float aa = 0.5 / max(freq, 1.0);
    aa = clamp(aa, 0.001, 0.08);

    float on  = smoothstep(0.0, aa, x);
    float off = smoothstep(duty, duty + aa, x);

    return on - off;
}

void main() {
    vec2 uv = isf_FragNormCoord.xy;
    float t = TIME * globalSpeed;

    float bass = clamp(audioBass * bassReact, 0.0, 1.0);
    float mid  = clamp(audioMid  * midReact,  0.0, 1.0);
    float high = clamp(audioHigh * highReact, 0.0, 1.0);

    float audioAll = clamp(bass * 0.55 + mid * 0.25 + high * 0.35, 0.0, 1.0);

    float cols = max(floor(gridCols), 1.0);
    float rows = max(floor(gridRows), 1.0);

    // Global horizontal glitch band
    float bandID = floor(uv.y * 120.0 + t * (8.0 + high * 24.0));
    float bandRnd = h1(bandID);
    float bandTrigger = step(0.90 - high * 0.18, bandRnd);

    uv.x += (bandRnd - 0.5) * glitchAmount * 0.16 * bandTrigger * (0.3 + audioAll * 1.8);

    // Grid
    vec2 cellF  = vec2(uv.x * cols, uv.y * rows);
    vec2 cellId = floor(cellF);
    vec2 cUV    = fract(cellF);

    // Gap border
    float g = gapSize;

    if (cUV.x < g || cUV.x > 1.0 - g || cUV.y < g || cUV.y > 1.0 - g) {
        float gapColor = 0.0;
        if (invertAll) gapColor = 1.0;
        gl_FragColor = vec4(vec3(gapColor), 1.0);
        return;
    }

    vec2 iUV = clamp((cUV - g) / max(1.0 - 2.0 * g, 0.001), 0.0, 1.0);

    // Per-cell random values
    float rDir   = h2(cellId);
    float rFreq  = h2s(cellId, 1.0);
    float rInv   = h2s(cellId, 2.0);
    float rMode  = h2s(cellId, 3.0);
    float rShift = h2s(cellId, 4.0);
    float rDuty  = h2s(cellId, 5.0);
    float rPhase = h2s(cellId, 6.0);
    float rBlock = h2s(cellId, 7.0);

    // Cell audio assignment
    float cx = cellId.x / max(cols - 1.0, 1.0);

    float wBass = smoothstep(0.65, 0.0, cx);
    float wHigh = smoothstep(0.35, 1.0, cx);
    float wMid  = 1.0 - abs(cx - 0.5) * 2.0;
    wMid = clamp(wMid, 0.0, 1.0);

    if (rMode < 0.12) {
        wBass = 1.0; wMid = 0.0; wHigh = 0.0;
    } else if (rMode < 0.24) {
        wBass = 0.0; wMid = 1.0; wHigh = 0.0;
    } else if (rMode < 0.36) {
        wBass = 0.0; wMid = 0.0; wHigh = 1.0;
    }

    float cellAudio = clamp(bass * wBass + mid * wMid + high * wHigh, 0.0, 1.0);

    // Direction
    bool vertical = rDir < dirMix;

    float coord = vertical ? iUV.x : iUV.y;
    float cross = vertical ? iUV.y : iUV.x;

    // Digital stepped deformation
    float stepBand = floor(cross * mix(12.0, 80.0, high));
    float stepRnd  = h1(stepBand + rPhase * 100.0 + floor(t * (2.0 + high * 12.0)));

    float digitalShift = (stepRnd - 0.5) * glitchAmount * 0.08 * high;
    float bassShift = (rShift > 0.5 ? 1.0 : -1.0) * bass * 0.16;

    coord += digitalShift + bassShift;

    // Barcode density
    float fMult = mix(1.0 - freqVariation * 0.6,
                      1.0 + freqVariation * 3.2,
                      rFreq);

    float freq = baseFreq * fMult;
    freq += high * baseFreq * 1.8;
    freq += cellAudio * baseFreq * 0.7;

    freq = max(freq, 1.0);

    float duty = mix(0.28, 0.72, rDuty);
    duty = mix(duty, 0.5, 0.35);

    float offset = t * (0.08 + high * 0.45) * (rShift > 0.5 ? 1.0 : -1.0);
    offset += bass * 0.15;

    float bars = barcodeStripe(coord, freq, offset, duty);

    // Secondary thin data lines
    float lineFreq = mix(4.0, 28.0, rFreq);
    float linePos = fract(cross * lineFreq + t * (0.15 + mid * 0.8) + rPhase);

    float thin = step(0.94 - high * 0.12, linePos);
    thin *= 0.6 + high * 0.4;

    // Digital block pattern
    vec2 blockCell = floor(iUV * vec2(8.0 + high * 18.0, 5.0 + mid * 12.0));
    float blockRand = h2(blockCell + cellId * 31.7 + floor(t * (2.0 + mid * 10.0)));

    float blocks = step(1.0 - blockAmount * (0.25 + mid * 0.75), blockRand);
    blocks *= 0.7;

    // Scanlines
    float scan = 0.5 + 0.5 * sin(uv.y * RENDERSIZE.y * 1.55);
    scan = mix(1.0, smoothstep(0.2, 1.0, scan), scanlineAmount);

    // High-frequency flicker
    float flick = 0.5 + 0.5 * sin(t * (20.0 + high * 80.0) + rPhase * 6.28318);
    float flickerMask = step(1.0 - flickerAmount * high, flick);

    // Bass flash
    float beatFlash = step(beatInvert, bass) * step(0.45, wBass);

    // Compose
    float v = bars;
    v = max(v, blocks * mid);
    v = max(v, thin * high);
    v = mix(v, 1.0 - v, flickerMask * high * 0.45);

    if (beatFlash > 0.5) {
        v = 1.0 - v;
    }

    if (rInv > 0.55) {
        v = 1.0 - v;
    }

    v *= scan;

    v = smoothstep(0.22 - audioAll * 0.12, 0.82 + audioAll * 0.12, v);

    float solidChance = 0.05 + bass * 0.08;
    if (rBlock < solidChance) {
        float solid = step(0.5, h2s(cellId, floor(t * 2.0)));
        v = mix(v, solid, 0.55 + bass * 0.35);
    }

    if (invertAll) {
        v = 1.0 - v;
    }

    v = clamp(v, 0.0, 1.0);

    gl_FragColor = vec4(vec3(v), 1.0);
}