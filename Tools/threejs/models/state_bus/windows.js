// The state bus: the band of windows on both sides, with panes that slide, or open with bars.
import * as THREE from "three";
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";
import { std, W, YB, YT } from "./measures.js";
import { DZ0, DZ1, ZE, ZS } from "./shapes.js";

/** The band of windows on both sides, with panes that slide, or open with bars. */
export function windows(bus) {
  const { B, fast, add, bx, pil, body, chr, gl } = bus;
  const N = fast ? 9 : 7;
  for (const s of [1, -1]) {
    const z1 = s > 0 ? DZ0 - 0.08 : ZS - 1.22,
      z0 = ZE + 0.12,
      pw = (z1 - z0) / N,
      yL = YB + 0.05,
      yM = 2.47;
    const sh = new THREE.Shape();
    sh.moveTo(ZE, YB);
    sh.lineTo(ZS, YB);
    sh.lineTo(ZS, YT);
    sh.lineTo(ZE, YT);
    sh.closePath();
    const hole = (a, b, c, d) => {
      const h = new THREE.Path();
      h.moveTo(a, b);
      h.lineTo(c, b);
      h.lineTo(c, d);
      h.lineTo(a, d);
      h.closePath();
      sh.holes.push(h);
    };
    const pane = [];
    for (let i = 0; i < N; i++) {
      const a = z0 + i * pw + 0.045,
        b = z0 + (i + 1) * pw - 0.045;
      if (fast) {
        hole(a, yL, b, YT - 0.06);
        pane.push([a, yL, b, YT - 0.06]);
      } else {
        hole(a, yL, b, yM);
        hole(a, yM + 0.045, b, YT - 0.04);
        pane.push([a, yL, b, yM], [a, yM + 0.045, b, YT - 0.04]);
      }
    }
    if (s < 0) {
      hole(ZS - 1.12, YB + 0.02, ZS - 0.08, YT - 0.06);
      pane.push([ZS - 1.12, YB + 0.02, ZS - 0.08, YT - 0.06]);
    } else {
      hole(DZ0 + 0.02, YB, DZ1 - 0.02, YT - 0.06);
      pane.push([DZ0 + 0.02, YB, DZ1 - 0.02, YT - 0.06]);
    }
    const ge = new THREE.ExtrudeGeometry(sh, { depth: 0.045, bevelEnabled: false });
    const e = add(ge, pil);
    e.rotation.y = -Math.PI / 2;
    e.scale.z = s > 0 ? 1 : 1;
    e.position.x = s > 0 ? W / 2 + 0.002 : -W / 2 + 0.043; // shape x -> +z
    if (!fast) {
      const gs = pane.map(([a, b, c, d]) => {
        const p = new THREE.PlaneGeometry(c - a, d - b);
        p.rotateY((Math.PI / 2) * s);
        p.translate(s * (W / 2 - 0.03), (b + d) / 2, (a + c) / 2);
        return p;
      });
      add(mergeGeometries(gs), gl, false);
      // sliding pane middle rails and curtains
      for (let i = 0; i < N; i++) {
        const a = z0 + (i + 0.5) * pw;
        bx(0.03, yM - yL, 0.035, s * (W / 2 - 0.022), (yL + yM) / 2, a, pil);
      }
      B.cu ??= std(0xcdb68c, { roughness: 0.95, side: THREE.DoubleSide, emissive: 0xcdb68c, emissiveIntensity: 0 });
      const cu = B.cu;
      const cs = [];
      for (let i = 0; i < N; i++)
        for (const e of [0, 1]) {
          if ((i * 7 + e * 3 + (s > 0 ? 1 : 0)) % 4 === 0) continue;
          const w = 0.2,
            p = new THREE.PlaneGeometry(w, 0.8, 14, 1),
            v = p.attributes.position;
          for (let j = 0; j < v.count; j++) v.setZ(j, 0.022 * Math.sin((v.getX(j) / w) * 22));
          p.rotateY(Math.PI / 2);
          p.translate(s * (W / 2 - 0.1), YB + 0.45, z0 + (i + e) * pw + (e ? -0.14 : 0.14));
          cs.push(p);
        }
      add(mergeGeometries(cs), cu);
    } else {
      for (const y of [yL + 0.1, yL + 0.2]) bx(0.016, 0.016, z1 - z0, s * (W / 2 - 0.02), y, (z0 + z1) / 2, chr);
      bx(0.05, 0.05, z1 - z0, (s * W) / 2, YB + 0.02, (z0 + z1) / 2, body);
    }
  }
}
