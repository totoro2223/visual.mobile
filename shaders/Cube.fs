/*{
	"DESCRIPTION": "Wireframe cube made of grid lines on each face, rotating independently on the X, Y and Z axes with a seamless 10-second loop. Uses manual screen-space finite-difference anti-aliasing to avoid moire on dense or grazing-angle lines (no fwidth dependency). Same series as the wireframe sphere generator.",
	"CREDIT": "",
	"CATEGORIES": ["Generator", "Geometry"],
	"INPUTS": [
		{
			"NAME": "segCount",
			"TYPE": "float",
			"LABEL": "Line spacing (division count)",
			"DEFAULT": 8.0,
			"MIN": 1.0,
			"MAX": 30.0
		},
		{
			"NAME": "lineWidth",
			"TYPE": "float",
			"LABEL": "Line width",
			"DEFAULT": 1.2,
			"MIN": 0.2,
			"MAX": 6.0
		},
		{
			"NAME": "lineColor",
			"TYPE": "color",
			"LABEL": "Line color",
			"DEFAULT": [1.0, 1.0, 1.0, 1.0]
		},
		{
			"NAME": "bgColor",
			"TYPE": "color",
			"LABEL": "Background color",
			"DEFAULT": [0.067, 0.067, 0.067, 1.0]
		},
		{
			"NAME": "rotX",
			"TYPE": "float",
			"LABEL": "X axis rotations per loop",
			"DEFAULT": 0.0,
			"MIN": 0.0,
			"MAX": 5.0
		},
		{
			"NAME": "rotY",
			"TYPE": "float",
			"LABEL": "Y axis rotations per loop",
			"DEFAULT": 1.0,
			"MIN": 0.0,
			"MAX": 5.0
		},
		{
			"NAME": "rotZ",
			"TYPE": "float",
			"LABEL": "Z axis rotations per loop",
			"DEFAULT": 0.0,
			"MIN": 0.0,
			"MAX": 5.0
		}
	]
}*/

const float PI = 3.14159265359;
const float TWO_PI = 6.28318530718;
const float LOOP_SECONDS = 10.0;
const vec3 CAM_POS = vec3(0.0, 0.0, 3.2);
// half-extent chosen so the cube's circumscribed sphere has radius 1,
// matching the framing/scale of the sphere generator in this series.
const float HALF = 0.5773502691896258;

vec3 rotateX(vec3 p, float a) {
	float c = cos(a), s = sin(a);
	return vec3(p.x, c * p.y - s * p.z, s * p.y + c * p.z);
}
vec3 rotateY(vec3 p, float a) {
	float c = cos(a), s = sin(a);
	return vec3(c * p.x + s * p.z, p.y, -s * p.x + c * p.z);
}
vec3 rotateZ(vec3 p, float a) {
	float c = cos(a), s = sin(a);
	return vec3(c * p.x - s * p.y, s * p.x + c * p.y, p.z);
}

// Transform a world-space vector into the cube's unrotated local frame.
// (Inverse of applying rotateX then rotateY then rotateZ to local geometry.)
vec3 toLocal(vec3 v, float ax, float ay, float az) {
	v = rotateZ(v, -az);
	v = rotateY(v, -ay);
	v = rotateX(v, -ax);
	return v;
}

bool intersectBox(vec3 lo, vec3 ld, out float tNear, out float tFar) {
	vec3 invD = 1.0 / ld;
	vec3 t0s = (vec3(-HALF) - lo) * invD;
	vec3 t1s = (vec3(HALF) - lo) * invD;
	vec3 tsmall = min(t0s, t1s);
	vec3 tbig = max(t0s, t1s);
	tNear = max(max(tsmall.x, tsmall.y), tsmall.z);
	tFar = min(min(tbig.x, tbig.y), tbig.z);
	return tNear <= tFar && tFar > 0.0;
}

// Which face a local surface point lies on (0=X,1=Y,2=Z normal), and its
// 2D coordinate within that face using the other two axes.
void faceUV(vec3 p, out float faceId, out vec2 uv) {
	vec3 a = abs(p);
	if (a.x >= a.y && a.x >= a.z) { faceId = 0.0; uv = p.yz; }
	else if (a.y >= a.x && a.y >= a.z) { faceId = 1.0; uv = p.xz; }
	else { faceId = 2.0; uv = p.xy; }
}

float lineCoverage(float dist, float halfWidth, float period, float w) {
	w = max(w, 1e-5);
	float edgeLo = halfWidth - w * 0.5;
	float edgeHi = halfWidth + w * 0.5;
	float raw = 1.0 - smoothstep(edgeLo, edgeHi, dist);

	float avg = clamp((2.0 * halfWidth) / period, 0.0, 1.0);
	float blend = clamp((w - period * 0.5) / (period * 0.5 + 1e-5), 0.0, 1.0);

	return mix(raw, avg, blend);
}

float foldToHalfPeriod(float x, float spacing) {
	float m = mod(x + HALF, spacing);
	return min(m, spacing - m);
}

void main() {
	vec2 fc = isf_FragNormCoord.xy;
	vec2 px = 1.0 / RENDERSIZE;
	float aspect = RENDERSIZE.x / RENDERSIZE.y;

	vec2 uv0 = fc * 2.0 - 1.0; uv0.x *= aspect;
	vec2 uvX = (fc + vec2(px.x, 0.0)) * 2.0 - 1.0; uvX.x *= aspect;
	vec2 uvY = (fc + vec2(0.0, px.y)) * 2.0 - 1.0; uvY.x *= aspect;

	vec3 rd0 = normalize(vec3(uv0, -1.4));
	vec3 rdX = normalize(vec3(uvX, -1.4));
	vec3 rdY = normalize(vec3(uvY, -1.4));

	// Wrap TIME before use so the sin/cos argument stays small (keeps GPU
	// trig precise) and guarantees an exact seam-free 10 second loop.
	float phase = mod(TIME, LOOP_SECONDS) / LOOP_SECONDS * TWO_PI;
	float nx = floor(rotX + 0.5);
	float ny = floor(rotY + 0.5);
	float nz = floor(rotZ + 0.5);
	float ax = phase * nx;
	float ay = phase * ny;
	float az = phase * nz;

	vec3 loLocal = toLocal(CAM_POS, ax, ay, az);
	vec3 ld0 = toLocal(rd0, ax, ay, az);
	vec3 ldX = toLocal(rdX, ax, ay, az);
	vec3 ldY = toLocal(rdY, ax, ay, az);

	float tNear0, tFar0, tNearX, tFarX, tNearY, tFarY;
	bool hit0 = intersectBox(loLocal, ld0, tNear0, tFar0);

	vec4 col = bgColor;

	if (hit0) {
		vec3 pNear0 = loLocal + ld0 * tNear0;
		vec3 pFar0 = loLocal + ld0 * tFar0;
		float faceNear0, faceFar0;
		vec2 uvNear0, uvFar0;
		faceUV(pNear0, faceNear0, uvNear0);
		faceUV(pFar0, faceFar0, uvFar0);

		bool hitX = intersectBox(loLocal, ldX, tNearX, tFarX);
		bool hitY = intersectBox(loLocal, ldY, tNearY, tFarY);

		float spacing = (2.0 * HALF) / max(segCount, 1.0);
		float fallback = spacing * 0.75;

		vec2 wNear = vec2(fallback, fallback);
		vec2 wFar = vec2(fallback, fallback);

		if (hitX) {
			vec3 pNearX = loLocal + ldX * tNearX;
			vec3 pFarX = loLocal + ldX * tFarX;
			float fN, fF; vec2 uvN, uvF;
			faceUV(pNearX, fN, uvN);
			faceUV(pFarX, fF, uvF);
			if (fN == faceNear0) wNear = min(wNear, abs(uvN - uvNear0));
			if (fF == faceFar0) wFar = min(wFar, abs(uvF - uvFar0));
		}
		if (hitY) {
			vec3 pNearY = loLocal + ldY * tNearY;
			vec3 pFarY = loLocal + ldY * tFarY;
			float fN, fF; vec2 uvN, uvF;
			faceUV(pNearY, fN, uvN);
			faceUV(pFarY, fF, uvF);
			if (fN == faceNear0) wNear = min(wNear, abs(uvN - uvNear0));
			if (fF == faceFar0) wFar = min(wFar, abs(uvF - uvFar0));
		}

		float halfWidth = 0.005 * lineWidth;

		float dUNear = foldToHalfPeriod(uvNear0.x, spacing);
		float dVNear = foldToHalfPeriod(uvNear0.y, spacing);
		float covUNear = lineCoverage(dUNear, halfWidth, spacing, wNear.x);
		float covVNear = lineCoverage(dVNear, halfWidth, spacing, wNear.y);
		float maskNear = max(covUNear, covVNear);

		float dUFar = foldToHalfPeriod(uvFar0.x, spacing);
		float dVFar = foldToHalfPeriod(uvFar0.y, spacing);
		float covUFar = lineCoverage(dUFar, halfWidth, spacing, wFar.x);
		float covVFar = lineCoverage(dVFar, halfWidth, spacing, wFar.y);
		float maskFar = max(covUFar, covVFar);

		vec3 worldNear = CAM_POS + rd0 * tNear0;
		vec3 worldFar = CAM_POS + rd0 * tFar0;
		float shadeNear = 0.2 + 0.75 * ((worldNear.z + 1.0) * 0.5);
		float shadeFar = 0.2 + 0.75 * ((worldFar.z + 1.0) * 0.5);

		float alphaNear = maskNear * shadeNear;
		float alphaFar = maskFar * shadeFar;

		col = mix(col, vec4(lineColor.rgb, 1.0), alphaFar);
		col = mix(col, vec4(lineColor.rgb, 1.0), alphaNear);
	}

	gl_FragColor = col;
}