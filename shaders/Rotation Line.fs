/*{
    "DESCRIPTION": "BPM driven fragmented bar with noise blur, centered line, tilt oscillation with jitter and BPM",
    "CATEGORIES": [ "Generator" ],
    "INPUTS": [
        { 
            "NAME":"speedBpm",
            "TYPE":"float",
            "DEFAULT":60.0,
            "MIN":0.0,
            "MAX":600.0 
        },
        { 
            "NAME":"distortBPM",
            "TYPE":"float",
            "DEFAULT":60.0,
            "MIN":0.0,
            "MAX":600.0 
        },
        { 
            "NAME":"distortAmount",
            "TYPE":"float",
            "DEFAULT":0.5,
            "MIN":0.0,
            "MAX":5.0 
        },
        { 
            "NAME":"distortTime",
            "TYPE":"float",
            "DEFAULT":0.5,
            "MIN":0.01,
            "MAX":2.0
        },
        { 
            "NAME":"fragmentCount",
            "TYPE":"float",
            "DEFAULT":30.0,
            "MIN":1.0,
            "MAX":200.0 
        },
        { 
            "NAME":"fragmentScatter",
            "TYPE":"float",
            "DEFAULT":1.0,
            "MIN":0.0,
            "MAX":5.0
        },
        { 
            "NAME":"noiseBlur",
            "TYPE":"float",
            "DEFAULT":0.1,
            "MIN":0.0,
            "MAX":0.2
        },
        {
            "NAME":"tiltAmount",
            "TYPE":"float",
            "DEFAULT":0.3,
            "MIN":0.0,
            "MAX":1.0
        },
        {
            "NAME":"tiltBPM",
            "TYPE":"float",
            "DEFAULT":30.0,
            "MIN":0.0,
            "MAX":600.0
        },
        {
            "NAME":"rotationJitterAmount",
            "TYPE":"float",
            "DEFAULT":0.05,
            "MIN":0.0,
            "MAX":0.5
        }
    ]
}*/

float rand(float n)
{
    return fract(sin(n)*43758.5453123);
}

float noise(vec2 p)
{
    return rand(dot(p,vec2(12.9898,78.233)));
}

void main()
{
    vec2 uv = isf_FragNormCoord.xy;
    vec2 center = vec2(0.5,0.5);
    vec2 posUV = uv - center;

    float thickness = 1.0/6.0;
    float pos = 0.5 - thickness*0.5;

    float beatTime = TIME * distortBPM / 60.0;
    float beatPhase = fract(beatTime);
    float beatIndex = floor(beatTime);

    float pulse = smoothstep(distortTime,0.0,beatPhase);

    float fragID = floor(rand(floor(uv.y*fragmentCount))*fragmentCount*fragmentScatter);

    float r = rand(fragID + beatIndex*13.0);

    float warp = (r-0.5)*2.0 * distortAmount * pulse;

    float tiltPhase = TIME * tiltBPM / 60.0;
    float baseTilt = sin(tiltPhase * 6.2831853) * tiltAmount;

    float jitter = (rand(floor(uv.y*fragmentCount + TIME*tiltBPM))*2.0-1.0) * rotationJitterAmount;

    float tilt = baseTilt + jitter;

    float x = posUV.x + posUV.y * tilt + center.x + warp;

    float n = (noise(uv*vec2(800.0,400.0))-0.5)*noiseBlur;

    float edge1 = smoothstep(pos+n, pos+n+noiseBlur, x);
    float edge2 = smoothstep(pos+thickness+n, pos+thickness+n+noiseBlur, x);

    float bar = edge1 - edge2;

    gl_FragColor = vec4(vec3(bar),1.0);
}