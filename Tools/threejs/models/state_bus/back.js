// The state bus: tail lamps, bumper, ladder and the carrier on the roof.
import * as THREE from "three";
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";
import { L, std, W, YP } from "./measures.js";
import { zF } from "./shapes.js";

/** Tail lamps, bumper, ladder and the carrier on the roof. */
export function back(bus) {
  const { B, fast, add, bx, blk } = bus;
  B.tl = new THREE.MeshStandardMaterial({ color: 0x8a0c0c, roughness: 0.25, emissive: 0xff1408, emissiveIntensity: 0 });
  B.bl = B.tl.clone();
  for (const s of [-1, 1]) {
    const z = zF(s * 1.02, 1, -1) - 0.012;
    for (const [y, m] of [
      [1.02, B.tl],
      [1.18, B.il],
      [0.88, B.bl],
    ]) {
      const e = add(new THREE.CylinderGeometry(0.062, 0.066, 0.035, 24).rotateX(Math.PI / 2), m);
      e.position.set(s * 0.99, y, z);
    }
    bx(0.17, 0.5, 0.02, s * 0.99, 1.03, z + 0.01, blk, 0.008);
  }
  bx(W - 0.1, 0.14, 0.1, 0, 0.5, -L / 2 - 0.02, blk, 0.03);
  {
    const ro = std(fast ? 0x8a8a86 : 0x2b2e31, { roughness: 0.5, metalness: 0.4 }),
      R = [],
      t = (w, h, d, x, y, z) => {
        const e = new THREE.BoxGeometry(w, h, d);
        e.translate(x, y, z);
        R.push(e);
      };
    for (const x of [-0.95, 0.95]) for (const y of [YP + 0.1, YP + 0.24]) t(0.025, 0.025, 3.0, x, y, -3.4);
    for (const z of [-1.9, -4.9]) for (const y of [YP + 0.1, YP + 0.24]) t(1.9, 0.025, 0.025, 0, y, z);
    for (let i = 0; i < 5; i++) for (const x of [-0.95, 0.95]) t(0.022, 0.26, 0.022, x, YP + 0.12, -1.9 - i * 0.75);
    for (let i = 0; i < 9; i++) t(1.9, 0.018, 0.04, 0, YP + 0.07, -1.95 - i * 0.36);
    for (const x of [0.62, 0.92]) t(0.025, 2.2, 0.025, x, 2.1, -L / 2 - 0.07);
    for (let i = 0; i < 7; i++) t(0.3, 0.022, 0.022, 0.77, 1.1 + i * 0.32, -L / 2 - 0.07);
    add(mergeGeometries(R), ro);
  }
}
