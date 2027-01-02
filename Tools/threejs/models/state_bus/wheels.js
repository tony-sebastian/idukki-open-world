// The state bus: four of them, double behind.
import * as THREE from "three";
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";
import { FA, RA, std, W, YR } from "./measures.js";

/** Four of them, double behind. */
export function wheels(bus) {
  const { q, g, B, chr } = bus;
  {
    const ty = new THREE.LatheGeometry(
        [
          [0.27, -0.13],
          [0.4, -0.145],
          [0.47, -0.14],
          [0.505, -0.115],
          [0.51, -0.06],
          [0.495, -0.055],
          [0.495, -0.045],
          [0.51, -0.04],
          [0.51, 0.04],
          [0.495, 0.045],
          [0.495, 0.055],
          [0.51, 0.06],
          [0.505, 0.115],
          [0.47, 0.14],
          [0.4, 0.145],
          [0.27, 0.13],
        ].map((p) => new THREE.Vector2(...p)),
        48,
      ).rotateZ(Math.PI / 2),
      tm = std(0x17181a, { roughness: 0.9 }),
      rm = std(q.rim, { roughness: 0.5, metalness: 0.25, side: THREE.DoubleSide });
    const rf = new THREE.LatheGeometry(
        [
          [0, 0.09],
          [0.1, 0.09],
          [0.11, 0.04],
          [0.17, 0.02],
          [0.23, -0.02],
          [0.265, 0.07],
          [0.285, 0.12],
          [0.285, -0.12],
        ].map((p) => new THREE.Vector2(...p)),
        36,
      ).rotateZ(-Math.PI / 2),
      rr = new THREE.LatheGeometry(
        [
          [0, 0.1],
          [0.1, 0.1],
          [0.115, 0.02],
          [0.12, -0.06],
          [0.22, -0.09],
          [0.265, 0.05],
          [0.285, 0.12],
          [0.285, -0.12],
        ].map((p) => new THREE.Vector2(...p)),
        36,
      ).rotateZ(-Math.PI / 2);
    const nut = new THREE.CylinderGeometry(0.016, 0.016, 0.04, 6).rotateZ(Math.PI / 2),
      hole = new THREE.CircleGeometry(0.03, 16).rotateY(Math.PI / 2);
    for (const [z, re] of [
      [FA, 0],
      [RA, 1],
    ])
      for (const s of [1, -1]) {
        const st = new THREE.Group(),
          w = new THREE.Group();
        st.position.set(s * (W / 2 - (re ? 0.19 : 0.17)), YR, z);
        st.add(w);
        g.add(st);
        const T = new THREE.Mesh(ty, tm);
        T.castShadow = T.receiveShadow = true;
        w.add(T);
        if (re) {
          const t2 = T.clone();
          t2.position.x = -s * 0.32;
          w.add(t2);
        }
        const R = new THREE.Mesh(re ? rr : rf, rm);
        if (s < 0) R.rotation.y = Math.PI;
        R.castShadow = true;
        w.add(R);
        const G = [];
        for (let i = 0; i < 10; i++) {
          const a = (i * Math.PI) / 5,
            n = nut.clone();
          n.translate(s * (re ? -0.055 : 0.035), 0.165 * Math.cos(a), 0.165 * Math.sin(a));
          G.push(n);
        }
        w.add(new THREE.Mesh(mergeGeometries(G), chr));
        const H = [];
        for (let i = 0; i < 8; i++) {
          const a = ((i + 0.5) * Math.PI) / 4,
            h = hole.clone();
          h.scale(s, 1, 1);
          h.translate(s * (re ? -0.02 : 0.035), 0.235 * Math.cos(a), 0.235 * Math.sin(a));
          H.push(h);
        }
        w.add(new THREE.Mesh(mergeGeometries(H), std(0x08090a, { side: THREE.DoubleSide, roughness: 1 })));
        B.wheels.push(w);
        if (!re) B.steer.push(st);
      }
  }
}
