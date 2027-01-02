// The state bus: lamps, indicators and fog lamps, the bars of the grille, raised, wipers and mirrors.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";
import { L, std, W } from "./measures.js";
import { zF } from "./shapes.js";

/** Lamps, indicators and fog lamps. */
export function headLamps(bus) {
  const { g, B, add, bx, chr } = bus;
  B.hl = new THREE.MeshBasicMaterial({ color: 0x222222 });
  B.il = new THREE.MeshStandardMaterial({ color: 0xd87a10, roughness: 0.25, emissive: 0xff8a10, emissiveIntensity: 0 });
  B.fog = std(0xe8b020, { roughness: 0.2 });
  const lens = std(0xdfe6ea, { roughness: 0.12, metalness: 0.35 });
  for (const s of [-1, 1]) {
    for (const [a, i] of [
      [0.7, 0],
      [0.945, 1],
    ]) {
      const x = s * a,
        z = zF(x, 1.03) + 0.004;
      const ry = s * (i ? 0.22 : 0.06);
      const G = new THREE.Group();
      G.position.set(x, 1.03, z);
      G.rotation.y = ry;
      g.add(G);
      const rg = new THREE.Mesh(new THREE.TorusGeometry(0.098, 0.012, 10, 36), chr),
        pl = new THREE.Mesh(new THREE.CircleGeometry(0.097, 36), lens),
        bu = new THREE.Mesh(new THREE.SphereGeometry(0.092, 24, 12, 0, 6.283, 0, 1.25).rotateX(Math.PI / 2), B.hl);
      bu.scale.z = 0.32;
      bu.position.z = -0.018;
      rg.position.z = 0.006;
      G.add(rg, pl, bu);
    }
    const x = s * 1.135,
      z = zF(x, 1.03);
    const e = bx(0.055, 0.235, 0.045, x, 1.03, z + 0.008, B.il, 0.012);
    e.rotation.y = s * 0.62;
    const f = add(new THREE.SphereGeometry(0.052, 16, 10), B.fog);
    f.scale.z = 0.45;
    f.position.set(s * 0.98, 0.6, zF(s * 0.98, 0.6));
  }
}

/** The bars of the grille, raised. */
export function grille(bus) {
  const { add, blk, body, chr } = bus;
  {
    const S = [];
    for (let i = 0; i < 8; i++) {
      const y = 1.383 - i * 0.075,
        w = 2 * (0.4 + (y - 0.86) * 0.2) + 0.02,
        b = new RoundedBoxGeometry(w, 0.03, 0.03, 2, 0.01).toNonIndexed();
      b.translate(0, y, zF(0, 1.1) + 0.006);
      S.push(b);
    }
    add(mergeGeometries(S), body);
    const r = add(new THREE.TorusGeometry(0.055, 0.01, 8, 28), chr);
    r.position.set(0, 1.12, zF(0, 1.1) + 0.03);
    const y = add(new THREE.CylinderGeometry(0.045, 0.045, 0.02, 24).rotateX(Math.PI / 2), blk);
    y.position.set(0, 1.12, zF(0, 1.1) + 0.022);
  }
}

/** Wipers and mirrors. */
export function mirrors(bus) {
  const { g, fast, add, bx, blk } = bus;
  {
    const wp = (x, a) => {
      const G = new THREE.Group();
      G.position.set(x, 2.9, zF(x, 2.9) + 0.022);
      G.rotation.z = a;
      const m = new THREE.Mesh(new THREE.BoxGeometry(0.018, 0.62, 0.012), blk);
      m.position.y = -0.31;
      const n = new THREE.Mesh(new THREE.BoxGeometry(0.012, 0.62, 0.02), blk);
      n.position.set(0.03, -0.72, 0.02);
      n.rotation.z = -0.06;
      G.add(m, n);
      G.rotation.x = -0.085;
      g.add(G);
    };
    wp(-0.1, 0.1);
  }
  for (const s of [-1, 1]) {
    const x = s * (W / 2 + 0.24),
      z = L / 2 + 0.02;
    const tb = (a, b) => {
      const A = new THREE.Vector3(...a),
        C = new THREE.Vector3(...b),
        h = A.distanceTo(C),
        e = add(new THREE.CylinderGeometry(0.013, 0.013, h, 8), fast ? blk : std(0xe8e8e4));
      e.position.copy(A).add(C).multiplyScalar(0.5);
      e.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), C.sub(A).normalize());
    };
    tb([s * 1.2, 2.84, L / 2 - 0.38], [x, 2.8, z]);
    tb([s * 1.2, 2.66, L / 2 - 0.38], [x, 2.62, z]);
    tb([x, 2.82, z], [x, 2.3, z]);
    bx(0.2, 0.4, 0.07, x, 2.38, z - 0.02, blk, 0.03);
    const mr = add(new THREE.PlaneGeometry(0.16, 0.34), std(0xffffff, { metalness: 1, roughness: 0.05 }));
    mr.rotation.y = Math.PI;
    mr.position.set(x, 2.38, z - 0.058);
  }
}
