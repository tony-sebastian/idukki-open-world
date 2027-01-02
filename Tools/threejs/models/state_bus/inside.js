// The state bus: inside.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";
import { FA, L, RA, std, W, YR, YT } from "./measures.js";
import { DZ0, DZ1, driversPlace, sideGeo, ZE, ZS } from "./shapes.js";

/** What is under it, the wells of the wheels, the floor with its steps at the door, and the lining. */
export function floor(bus) {
  const { B, add, bx, dk } = bus;
  bx(W - 0.72, 0.34, L - 0.9, 0, 0.62, 0, dk);
  for (const z of [FA, RA]) {
    const wm = std(0x090a0b, { roughness: 1, side: THREE.BackSide });
    for (const s of [1, -1]) {
      const e = add(new THREE.CylinderGeometry(0.6, 0.6, 0.62, 28, 1, true, 0, Math.PI).rotateZ(Math.PI / 2), wm, false);
      e.position.set(s * (W / 2 - 0.32), YR, z);
    }
  }
  B.fl = std(0x3a3d42, { roughness: 0.8, emissive: 0x3a3d42, emissiveIntensity: 0 });
  bx(W - 0.06, 0.05, DZ0 - ZE, 0, 1.0, (DZ0 + ZE) / 2, B.fl);
  // At the door the floor is open: two steps up, and room for the door to fold into.
  const well = 0.74;
  bx(W - 0.06 - well, 0.05, ZS - DZ0, -well / 2, 1.0, (ZS + DZ0) / 2, B.fl);
  bx(0.24, 0.28, DZ1 - DZ0, W / 2 - 0.62, 0.64, (DZ0 + DZ1) / 2, B.fl);
  bx(0.02, 0.24, DZ1 - DZ0, W / 2 - well, 0.89, (DZ0 + DZ1) / 2, dk);
  for (const z of [DZ0 - 0.01, DZ1 + 0.02]) bx(well - 0.04, 0.56, 0.02, W / 2 - well / 2 - 0.02, 0.73, z, dk);
  B.ce = std(0xd8d4c6, { roughness: 0.8, emissive: 0xd8d4c6, emissiveIntensity: 0 });
  bx(W - 0.05, 0.03, ZS - ZE, 0, YT + 0.0, 0, B.ce);
  B.ce.side = THREE.DoubleSide;
  for (const side of [1, -1]) add(sideGeo(side), B.ce, false).position.x = -0.012 * side; // the paint of the outside is not seen from within
}

/** Two and two, with the bars to hold on to. */
export function seats(bus) {
  const { q, B, add, blk, chr } = bus;
  {
    const se = std(q.seat, { roughness: 0.8, emissive: q.seat, emissiveIntensity: 0 });
    B.seat = se;
    const G = [];
    const base = new RoundedBoxGeometry(0.44, 0.12, 0.44, 2, 0.04),
      back = new RoundedBoxGeometry(0.43, 0.72, 0.1, 2, 0.045),
      n = 11;
    B.seats = [];
    for (let i = 0; i < n; i++)
      for (const x of [-0.98, -0.53, 0.53, 0.98]) {
        const z = ZS - 1.55 - i * 0.76;
        if (x > 0 && i === 0) continue;
        const a = base.clone();
        a.translate(x, 1.42, z);
        const b = back.clone();
        b.rotateX(-0.16);
        b.translate(x, 1.83, z - 0.27);
        G.push(a.toNonIndexed(), b.toNonIndexed());
        B.seats.push([x, 1.48, z]);
      }
    for (const e of G) e.deleteAttribute("uv");
    add(mergeGeometries(G), se);
    const lg = [];
    for (let i = 0; i < n; i++)
      for (const x of [-0.75, 0.75]) {
        const c = new THREE.BoxGeometry(0.05, 0.38, 0.36);
        c.translate(x, 1.2, ZS - 1.55 - i * 0.76);
        lg.push(c);
      }
    add(mergeGeometries(lg), blk);
    const h = [];
    for (let i = 0; i < n; i++)
      for (const x of [-0.75, 0.75]) {
        const c = new THREE.CylinderGeometry(0.013, 0.013, 0.82, 8).rotateZ(Math.PI / 2);
        c.translate(x, 2.16, ZS - 1.88 - i * 0.76);
        h.push(c);
      }
    add(mergeGeometries(h), chr);
  }
}

/** The driver's place, and the lamps under the roof. */
export function cabin(bus) {
  const { g, B, add, bx, blk, chr } = bus;
  bx(1.56, 0.34, 0.34, -0.295, 1.55, L / 2 - 0.48, blk, 0.06); // it ends where the door begins
  {
    const sw = new THREE.Group();
    B.sw = sw;
    const t = new THREE.Mesh(new THREE.TorusGeometry(0.25, 0.017, 10, 40), blk);
    sw.add(t);
    for (let i = 0; i < 3; i++) {
      const e = new THREE.Mesh(new THREE.BoxGeometry(0.02, 0.25, 0.02), blk);
      const a = Math.PI + i * 2.094; // one spoke downwards: the dials are seen between the other two
      e.position.set(-0.125 * Math.sin(a), 0.125 * Math.cos(a), 0);
      e.rotation.z = a;
      sw.add(e);
    }
    sw.position.set(-0.72, 1.86, L / 2 - 0.8);
    sw.rotation.x = -1.05;
    g.add(sw);
  }
  bx(0.5, 0.12, 0.48, -0.72, 1.42, L / 2 - 1.35, B.seat, 0.04);
  bx(0.5, 0.7, 0.1, -0.72, 1.8, L / 2 - 1.62, B.seat, 0.04);
  bx(W - 0.2, 0.03, 0.03, 0, 2.0, L / 2 - 1.95, chr);
  driversPlace(bx, add, { dark: blk, steel: chr, front: L / 2, from: ZE + 0.45, rail: YT - 0.17 });
  // cabin lamps
  B.lampM = new THREE.MeshBasicMaterial({ color: 0x000000 });
  for (let i = 0; i < 4; i++) {
    const e = bx(0.1, 0.03, 0.7, 0, YT - 0.03, 3.0 - i * 2.1, B.lampM);
    e.castShadow = false;
  }
}
