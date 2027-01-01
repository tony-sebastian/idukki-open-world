// The shapes of the state buses: the curve of the front, the sides with their openings, and the driver's place.
import * as THREE from "three";
import { CR, FA, L, RA, W, Y0, YB, YR, YS } from "./measures.js";
// ---- shapes. plan curve of the front: gentle crown + rounded corners
export const xs = (() => {
  const a = [];
  for (let i = 0; i <= 10; i++) {
    const p = ((i / 10) * Math.PI) / 2;
    a.push([-(W / 2 - CR) - CR * Math.cos(p), 0]);
  }
  for (let i = 1; i < 20; i++) a.push([-(W / 2 - CR) + (i / 20) * (W - 2 * CR), 0]);
  for (let i = 0; i <= 10; i++) {
    const p = ((i / 10) * Math.PI) / 2;
    a.push([W / 2 - CR + CR * Math.sin(p), 0]);
  }
  return a.map((v) => v[0]);
})();
export const zF = (x, y, sg = 1) => {
  const a = Math.abs(x),
    e = Math.max(0, a - (W / 2 - CR)),
    cr = (sg > 0 ? 0.09 : 0.04) * (a / (W / 2)) ** 2,
    r = CR - Math.sqrt(Math.max(0, CR * CR - e * e));
  let z = L / 2 - cr - r;
  if (sg > 0) {
    if (y > 1.72) z -= 0.11 * ((y - 1.72) / 1.24) ** 1.3;
    if (y < YS) z += 0.035 * Math.min(1, (YS - y) / 0.06) * (1 - (a / (W / 2)) ** 6);
  }
  if (y > 2.9) z -= 0.22 * ((y - 2.9) / 0.2) ** 2;
  return z * sg;
};
export function face(y0, y1, ny, sg, off = 0) {
  const P = [],
    U = [],
    I = [],
    n = xs.length;
  for (let j = 0; j <= ny; j++) {
    const y = lerp(y0, y1, j / ny);
    for (const x0 of xs) {
      const x = x0 * sg,
        k = y > 2.9 ? 1 - 0.07 * ((y - 2.9) / 0.2) ** 2 : 1;
      P.push(x * k, y, zF(x, y, sg) + off * sg);
      U.push(x0 / W + 0.5, j / ny);
    }
  }
  for (let j = 0; j < ny; j++)
    for (let i = 0; i < n - 1; i++) {
      const a = j * n + i,
        b = a + 1,
        c = a + n,
        d = c + 1;
      I.push(a, b, d, a, d, c);
    }
  const g = new THREE.BufferGeometry();
  g.setAttribute("position", new THREE.Float32BufferAttribute(P, 3));
  g.setAttribute("uv", new THREE.Float32BufferAttribute(U, 2));
  g.setIndex(I);
  g.computeVertexNormals();
  return g;
}
export const lerp = (a, b, u) => a + (b - a) * u,
  ZS = L / 2 - CR - 0.09,
  ZE = -L / 2 + CR + 0.04;
export function sideGeo(sg) {
  // lower body side with wheel arches; sg=+1 door side
  const s = new THREE.Shape(),
    a = 0.585,
    yc = YR;
  s.moveTo(ZE, Y0);
  const arc = (c) => {
    const t = Math.asin((yc - Y0) / a);
    s.lineTo(c - a * Math.cos(t), Y0);
    s.absarc(c, yc, a, Math.PI + t, -t, true);
    s.lineTo(c + a * Math.cos(t), Y0);
  };
  arc(RA);
  arc(FA);
  s.lineTo(ZS, Y0);
  s.lineTo(ZS, YB);
  s.lineTo(ZE, YB);
  s.closePath();
  if (sg > 0) {
    const h = new THREE.Path();
    h.moveTo(DZ0, 0.52);
    h.lineTo(DZ1, 0.52);
    h.lineTo(DZ1, YB - 0.001);
    h.lineTo(DZ0, YB - 0.001);
    h.closePath();
    s.holes.push(h);
  }
  const g = new THREE.ShapeGeometry(s, 28),
    p = g.attributes.position,
    u = g.attributes.uv;
  for (let i = 0; i < p.count; i++) {
    const z = p.getX(i),
      y = p.getY(i),
      d = L / 2 - z;
    u.setXY(i, (sg > 0 ? d : L - d) / L, (y - Y0) / (YB - Y0));
    p.setXYZ(i, (sg * W) / 2, y, z);
  }
  const id = g.index;
  if (sg > 0) {
    for (let i = 0; i < id.count; i += 3) {
      const t = id.getX(i);
      id.setX(i, id.getX(i + 1));
      id.setX(i + 1, t);
    }
  }
  g.computeVertexNormals();
  return fixN(g, sg);
}
export const fixN = (g, sg) => {
  const n = g.attributes.normal;
  for (let i = 0; i < n.count; i++) n.setXYZ(i, sg, 0, 0);
  return g;
};
export const DZ1 = ZS - 0.06,
  DZ0 = ZS - 0.88;
// What is round the driver of such a bus: the engine under its cover beside him, the long gear lever, three pedals, the column, the foot of his
// seat; and over the gangway the two rails that people hold on to.
export function driversPlace(bx, add, { dark, steel, front, from, rail }) {
  const floor = 1.03,
    x = -0.72;
  const tube = (a, b, r, m, sides = 10) => {
    const A = new THREE.Vector3(...a),
      way = new THREE.Vector3(...b).sub(A);
    const e = add(new THREE.CylinderGeometry(r, r, way.length(), sides), m);
    e.position.copy(A).addScaledVector(way, 0.5);
    e.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), way.normalize());
    return e;
  };
  bx(0.34, 0.33, 0.34, x, floor + 0.165, front - 1.35, dark, 0.02);
  bx(0.72, 0.46, 0.78, 0.07, floor + 0.22, front - 0.98, dark, 0.09);
  bx(0.56, 0.03, 0.6, 0.07, floor + 0.46, front - 0.98, dark, 0.014);
  tube([x, floor, front - 0.56], [x, 1.84, front - 0.79], 0.032, dark, 14);
  tube([x + 0.36, floor, front - 1.08], [x + 0.34, 1.34, front - 0.98], 0.011, steel);
  tube([x + 0.34, 1.34, front - 0.98], [x + 0.3, 1.66, front - 1.05], 0.011, steel);
  add(new THREE.SphereGeometry(0.03, 14, 10), dark).position.set(x + 0.3, 1.68, front - 1.055);
  for (const [dx, y, z, wide, high] of [
    [-0.14, 0.085, 0.735, 0.07, 0.2],
    [0, 0.15, 0.69, 0.09, 0.075],
    [0.15, 0.15, 0.665, 0.09, 0.075],
  ]) {
    const plate = bx(wide, 0.014, high, x + dx, floor + y, front - z, dark, 0.005);
    plate.rotation.x = -0.6;
    tube([x + dx, floor + y, front - z], [x + dx, floor + 0.3, front - 0.55], 0.008, steel, 6);
  }
  for (const side of [-0.34, 0.34]) {
    tube([side, rail, from], [side, rail, front - 1.95], 0.015, steel);
    for (let z = from + 0.1; z < front - 1.9; z += 1.35) tube([side, rail, z], [side, rail + 0.16, z], 0.009, steel, 6);
  }
}
