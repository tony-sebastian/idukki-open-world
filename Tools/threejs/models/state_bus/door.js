// The state bus: the folding door on the left in front, and the driver's on the right.
import * as THREE from "three";
import { std, W, YB } from "./measures.js";
import { DZ0, DZ1, ZS } from "./shapes.js";

/** The folding door on the left in front, and the driver's on the right. */
export function door(bus) {
  const { q, g, B, bx, dk, blk, pil, gl } = bus;
  {
    const dm = std(q.body, { roughness: 0.35 }),
      z = (DZ0 + DZ1) / 2,
      w = DZ1 - DZ0;
    // Two leaves: they bend inwards in the middle and lie together at the front post.
    B.door = new THREE.Group();
    g.add(B.door);
    B.leaf = new THREE.Group();
    g.add(B.leaf);
    for (const s of [-1, 1]) {
      const on = s > 0 ? B.door : B.leaf;
      const mk = (w, h, d, x, y, zz, m) => {
        const e = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m);
        e.position.set(x, y, zz);
        e.castShadow = true;
        on.add(e);
      };
      const c = z + (s * w) / 4,
        gap = 0.03;
      mk(0.035, 0.62, w / 2 - gap, W / 2 - 0.02, 0.84, c, dm);
      mk(0.035, 0.05, w / 2 - gap, W / 2 - 0.02, YB, c, pil);
      for (const e of [-1, 1]) mk(0.04, 1.4, 0.035, W / 2 - 0.02, 1.82, c + e * (w / 4 - 0.03), pil);
      const p = new THREE.Mesh(new THREE.PlaneGeometry(w / 2 - 0.08, 1.32), gl);
      p.rotation.y = Math.PI / 2;
      p.position.set(W / 2 - 0.03, 1.83, c);
      on.add(p);
    }
    bx(0.45, 0.1, w, W / 2 - 0.24, 0.47, z, dk);
  }
  // driver's door line + window sill (right)
  bx(0.012, 1.3, 0.012, -W / 2 - 0.002, 1.25, ZS - 1.16, dk);
  bx(0.03, 0.1, 0.03, -W / 2 - 0.02, 1.3, ZS - 1.05, blk);
}
