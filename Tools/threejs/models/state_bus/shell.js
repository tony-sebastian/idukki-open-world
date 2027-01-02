// The state bus: sides, front, back and roof, the windscreen, and the glass that all windows are of.
import * as THREE from "three";
import { sideTex } from "./livery.js";
import { frontTex, rearTex, screenTex } from "./livery_ends.js";
import { std, W, Y0, YP, YT } from "./measures.js";
import { face, sideGeo, ZE, ZS } from "./shapes.js";

/** Sides, front, back and roof. */
export function bodyShell(bus) {
  const { B, k, add, body, pm } = bus;
  for (const s of [1, -1]) {
    const m = pm(sideTex(k, s < 0));
    B.paint.push(m);
    add(sideGeo(s), m);
  }
  const fm = pm(frontTex(k));
  fm.side = THREE.FrontSide;
  add(face(Y0, 1.72, 14, 1), fm);
  add(face(Y0, YP, 26, -1), Object.assign(pm(rearTex(k)), { side: THREE.FrontSide }));
  B.paint.push(fm);
  add(face(2.94, YP, 4, 1), body);
  {
    const s = new THREE.Shape();
    const w = W / 2;
    s.moveTo(-w, YT);
    s.lineTo(-w, YT + 0.1);
    s.bezierCurveTo(-w, YP - 0.03, -w + 0.1, YP, -w + 0.3, YP);
    s.lineTo(w - 0.3, YP);
    s.bezierCurveTo(w - 0.1, YP, w, YP - 0.03, w, YT + 0.1);
    s.lineTo(w, YT);
    const ge = new THREE.ExtrudeGeometry(s, { depth: ZS - ZE + 0.3, bevelEnabled: false, curveSegments: 8 });
    ge.translate(0, 0, ZE - 0.12);
    add(ge, body);
  }
}

/** The windscreen, and the glass that all windows are of. */
export function glass(bus) {
  const { B, fast, k, add } = bus;
  const gl = new THREE.MeshPhysicalMaterial({
    color: 0x1a2228,
    roughness: 0.05,
    metalness: 0,
    transparent: true,
    opacity: fast ? 0.0 : 0.42,
    envMapIntensity: 1.6,
    side: THREE.DoubleSide,
    depthWrite: false,
  });
  B.glass = gl;
  const ws = gl.clone();
  B.screen = ws;
  ws.opacity = 0.3;
  add(face(1.72, 2.96, 12, 1, -0.012), ws, false);
  const sm = std(0xffffff, { map: screenTex(k), transparent: true, roughness: 0.35, alphaTest: 0.05 });
  add(face(1.72, 2.96, 12, 1), sm);
  B.within = Object.assign(sm.clone(), { map: screenTex(k, true), side: THREE.BackSide });
  add(face(1.72, 2.96, 12, 1), B.within);
  bus.gl = gl;
}
