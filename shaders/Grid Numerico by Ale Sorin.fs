/*{
	"DESCRIPTION": "Grid numerico con cuadrados perfectos, lineas centrales fijas y perimetrales gruesas",
	"CREDIT": "Ale apps - Donations paypal alesorin@gmail.com",
	"ISFVSN": "2",
	"CATEGORIES": ["Generator"],
	"INPUTS": [
		{
			"NAME": "tamano",
			"TYPE": "float",
			"DEFAULT": 0.08,
			"MIN": 0.02,
			"MAX": 0.3,
			"LABEL": "Tamano cuadrado"
		},
		{
			"NAME": "grosor_normal",
			"TYPE": "float",
			"DEFAULT": 0.003,
			"MIN": 0.001,
			"MAX": 0.015,
			"LABEL": "Grosor normal"
		},
		{
			"NAME": "grosor_especial",
			"TYPE": "float",
			"DEFAULT": 0.008,
			"MIN": 0.002,
			"MAX": 0.03,
			"LABEL": "Grosor especial"
		},
		{
			"NAME": "mostrar_numeros",
			"TYPE": "bool",
			"DEFAULT": true,
			"LABEL": "Mostrar numeros"
		}
	]
}*/

// Reemplaza (v >> bit) & 1 sin usar operadores de bits
// Equivalente a: floor(v / 2^bit) mod 2
float digitBit(int digit, int col, int row) {
	int r = 6 - row;
	int v = 0;
	if (digit == 0) {
		if (r == 0) v = 14; else if (r == 1) v = 17; else if (r == 2) v = 19;
		else if (r == 3) v = 21; else if (r == 4) v = 25; else if (r == 5) v = 17; else v = 14;
	} else if (digit == 1) {
		if (r == 0) v = 4; else if (r == 1) v = 12; else if (r == 2) v = 4;
		else if (r == 3) v = 4; else if (r == 4) v = 4; else if (r == 5) v = 4; else v = 14;
	} else if (digit == 2) {
		if (r == 0) v = 14; else if (r == 1) v = 17; else if (r == 2) v = 1;
		else if (r == 3) v = 6; else if (r == 4) v = 8; else if (r == 5) v = 16; else v = 31;
	} else if (digit == 3) {
		if (r == 0) v = 14; else if (r == 1) v = 17; else if (r == 2) v = 1;
		else if (r == 3) v = 6; else if (r == 4) v = 1; else if (r == 5) v = 17; else v = 14;
	} else if (digit == 4) {
		if (r == 0) v = 17; else if (r == 1) v = 17; else if (r == 2) v = 17;
		else if (r == 3) v = 31; else if (r == 4) v = 1; else if (r == 5) v = 1; else v = 1;
	} else if (digit == 5) {
		if (r == 0) v = 31; else if (r == 1) v = 16; else if (r == 2) v = 16;
		else if (r == 3) v = 30; else if (r == 4) v = 1; else if (r == 5) v = 17; else v = 14;
	} else if (digit == 6) {
		if (r == 0) v = 6; else if (r == 1) v = 8; else if (r == 2) v = 16;
		else if (r == 3) v = 30; else if (r == 4) v = 17; else if (r == 5) v = 17; else v = 14;
	} else if (digit == 7) {
		if (r == 0) v = 31; else if (r == 1) v = 1; else if (r == 2) v = 2;
		else if (r == 3) v = 4; else if (r == 4) v = 8; else if (r == 5) v = 8; else v = 8;
	} else if (digit == 8) {
		if (r == 0) v = 14; else if (r == 1) v = 17; else if (r == 2) v = 17;
		else if (r == 3) v = 14; else if (r == 4) v = 17; else if (r == 5) v = 17; else v = 14;
	} else if (digit == 9) {
		if (r == 0) v = 14; else if (r == 1) v = 17; else if (r == 2) v = 17;
		else if (r == 3) v = 15; else if (r == 4) v = 1; else if (r == 5) v = 2; else v = 12;
	}

	// (v >> (4-col)) & 1  =>  floor(v / pow(2, 4-col)) mod 2
	int bit = 4 - col;
	int divisor = 1;
	if (bit == 1) divisor = 2;
	else if (bit == 2) divisor = 4;
	else if (bit == 3) divisor = 8;
	else if (bit == 4) divisor = 16;

	int shifted = v / divisor;
	int modded = shifted - (shifted / 2) * 2; // mod 2 sin operador %
	return float(modded);
}

float drawNumber(vec2 cellUV, int num, float escala) {
	bool dosDig = (num >= 10);
	int dig1 = num / 10;
	int dig0 = num - dig1 * 10;
	if (!dosDig) { dig1 = num; dig0 = 0; }
	float totalW = dosDig ? 11.0 : 5.0;
	float fontScale = escala / 11.0;
	vec2 rel = (cellUV - vec2(0.5)) / fontScale;
	rel += vec2(totalW * 0.5, 3.5);
	int px = int(floor(rel.x));
	int py = int(floor(rel.y));
	if (py < 0 || py > 6) return 0.0;
	if (dosDig) {
		if (px >= 0 && px < 5) return digitBit(dig1, px, py);
		if (px >= 6 && px < 11) return digitBit(dig0, px - 6, py);
	} else {
		if (px >= 0 && px < 5) return digitBit(dig1, px, py);
	}
	return 0.0;
}

void main() {
	vec2 uv = isf_FragNormCoord;
	float aspect = RENDERSIZE.x / RENDERSIZE.y;

	vec2 uvS = vec2(uv.x * aspect, uv.y);
	float cs = tamano;

	float cxf = uvS.x / cs;
	float cyf = uvS.y / cs;
	int ci = int(floor(cxf));
	int cj = int(floor(cyf));
	float fx = fract(cxf);
	float fy = fract(cyf);

	int nX = int(ceil(aspect / cs));
	int nY = int(ceil(1.0 / cs));

	if (ci < 0 || ci >= nX || cj < 0 || cj >= nY) {
		gl_FragColor = vec4(0.0, 0.0, 0.0, 1.0);
		return;
	}

	float halfE_uvS = grosor_especial * 0.5;
	float halfN_uvS = grosor_normal   * 0.5;

	float linea = 0.0;

	// Bordes absolutos fijos
	if (uvS.x < halfE_uvS)          linea = 1.0;
	if (uvS.x > aspect - halfE_uvS) linea = 1.0;
	if (uvS.y < halfE_uvS)          linea = 1.0;
	if (uvS.y > 1.0 - halfE_uvS)    linea = 1.0;

	// Cruces centrales absolutas fijas
	if (abs(uvS.x - aspect * 0.5) < halfE_uvS) linea = 1.0;
	if (abs(uvS.y - 0.5)          < halfE_uvS) linea = 1.0;

	// Lineas internas normales
	if (ci > 0) {
		if (abs(uvS.x - float(ci) * cs) < halfN_uvS) linea = 1.0;
	}
	if (cj > 0) {
		if (abs(uvS.y - float(cj) * cs) < halfN_uvS) linea = 1.0;
	}

	// Numeros solo en celdas perimetrales
	float numero = 0.0;
	if (mostrar_numeros) {
		bool bIzq = (ci == 0);
		bool bDer = (ci == nX - 1);
		bool bInf = (cj == 0);
		bool bSup = (cj == nY - 1);

		if (bInf || bSup) {
			numero = drawNumber(vec2(fx, fy), ci + 1, 0.6);
		}
		if ((bIzq || bDer) && !bInf && !bSup) {
			numero = drawNumber(vec2(fx, fy), cj + 1, 0.6);
		}
	}

	float blanco = max(linea, numero);
	gl_FragColor = vec4(blanco, blanco, blanco, 1.0);
}