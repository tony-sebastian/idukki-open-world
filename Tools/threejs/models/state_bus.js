// The state buses of Kerala, built in code; photographs were only looked at: the Minnal and the Super Fast.
// Metres, front +Z, left (door) side +X, ground y = 0. First made for the Minnal reel, 2027-01-01.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";
import { bake } from "../lib/kit.js";
import { frontTex, K, rearTex, screenTex, sideTex, write } from "./state_bus/livery.js";
import { FA, L, loadFonts, RA, std, W, Y0, YB, YP, YR, YT } from "./state_bus/measures.js";
import { DZ0, DZ1, driversPlace, face, sideGeo, ZE, ZS, zF } from "./state_bus/shapes.js";

async function makeBus(k = "minnal") {
  const q = K[k],
    g = new THREE.Group(),
    B = { g, k, wheels: [], steer: [] },
    fast = k === "fast",
    env = 1;
  const add = (ge, m, sh = true) => {
      const e = new THREE.Mesh(ge, m);
      e.castShadow = sh;
      e.receiveShadow = true;
      g.add(e);
      return e;
    },
    bx = (w, h, d, x, y, z, m, r = 0) => {
      const e = add(r ? new RoundedBoxGeometry(w, h, d, 3, r) : new THREE.BoxGeometry(w, h, d), m);
      e.position.set(x, y, z);
      return e;
    };
  const pm = (map) => std(0xffffff, { map, roughness: 0.3, metalness: 0.02, envMapIntensity: env, side: THREE.DoubleSide }),
    dk = std(0x0e1012, { roughness: 0.75 }),
    blk = std(0x16181b, { roughness: 0.55 }),
    pil = std(q.pil, { roughness: 0.45 }),
    body = std(q.body, { roughness: 0.32 }),
    chr = std(0xc8ccd0, { metalness: 0.9, roughness: 0.22 });
  B.paint = [];
  // sides, front, back, roof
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
  // glass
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
  // window band on both sides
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
  // folding door (left front) with glass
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
  // wheels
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
  // under body, wheel wells, floor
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
  // seats 2 + 2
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
  // dashboard, wheel, driver seat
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
  // head lamps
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
  // grille slats raised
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
  // wipers + mirrors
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
  // tail lamps, bumper, ladder, carrier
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
  // head light sources, off until used
  B.sp = [-1, 1].map((s) => {
    const l = new THREE.SpotLight(0xffdfae, 0, 70, 0.44, 0.75, 1.5);
    l.position.set(s * 0.82, 1.05, L / 2 + 0.12);
    l.target.position.set(s * 0.55, -0.45, L / 2 + 15);
    g.add(l, l.target);
    return l;
  });
  B.sp[0].shadow.mapSize.set(1024, 1024);
  B.sp[0].shadow.bias = -0.0006;
  B.sp[0].shadow.normalBias = 0.04;
  B.sp[0].shadow.camera.near = 0.6;
  // state: head 0-1, tail, brake, cab 0-1, ind (left,right 0-1)
  B.set = (o = {}) => {
    const h = o.head ?? 0,
      c = o.cab ?? 0;
    B.hl.color.setRGB(0.1 + 5.2 * h, 0.1 + 4.4 * h, 0.11 + 3.2 * h);
    B.sp.forEach((l) => {
      l.intensity = (o.beam ?? 55) * h;
      l.visible = h > 0;
    });
    B.tl.emissiveIntensity = 2.2 * (o.tail ?? h);
    B.bl.emissiveIntensity = 4 * (o.brake ?? 0);
    B.il.emissiveIntensity = 3 * (o.ind ?? 0);
    B.seat.emissiveIntensity = 0.35 * c;
    if (B.cu) B.cu.emissiveIntensity = 0.32 * c;
    B.ce.emissiveIntensity = 0.42 * c;
    B.fl.emissiveIntensity = 0.25 * c;
    B.lampM.color.setRGB(1.9 * c + 0.05, 1.8 * c + 0.05, 1.5 * c + 0.05);
  };
  // place on the road and roll the wheels by the distance driven; dip = nose down (brakes)
  B.at = (x, z, yaw, dist, o = {}) => {
    g.position.set(x, o.y ?? 0, z);
    g.rotation.set(o.dip ?? 0, yaw, o.roll ?? 0, "YXZ");
    for (const w of B.wheels) w.rotation.x = (dist / YR) % (2 * Math.PI);
    for (const s of B.steer) s.rotation.y = o.steer ?? 0;
  };
  B.set();
  return B;
}

const SLOT_OF_COLOUR = {
  "17181a": "Rubber",
  "55585c": "Rim",
  "6a6e72": "Rim",
  d9b92c: "Rim",
  c8ccd0: "Metal",
  ffffff: "Mirror",
  e8e8e4: "Metal",
  "2b2e31": "Dark",
  "8a8a86": "Metal",
  "0e1012": "Dark",
  "16181b": "Dark",
  "14171a": "Dark",
  "08090a": "Dark",
  "090a0b": "Dark",
  dfe6ea: "LampGlass",
  cfcabb: "Lining",
};
/** The side of the front and back panels that is seen from the seats. */
function line(group) {
  const inside = std(0xcfcabb, { roughness: 0.8, side: THREE.BackSide }),
    made = [];
  for (const m of group.children)
    if (m.isMesh && m.material.map && m.material.side === THREE.FrontSide && !m.material.alphaTest) {
      const front = m.geometry.attributes.position.getZ(5) > 0;
      made.push(new THREE.Mesh(m.geometry.clone().translate(0, 0, front ? -0.075 : 0.03), inside));
    }
  group.add(...made);
}
/** options: {kind: 'minnal' | 'fast' | 'jet' | 'blue' | 'plain', realNames: bool, maker: bool, route: [from, to, town of the Super Fast]} */
export async function build(options = {}) {
  const kind = options.kind ?? "minnal";
  write(options);
  await loadFonts();
  const B = await makeBus(kind),
    g = B.g,
    middle = (FA + RA) / 2;
  line(g);
  g.position.z = -middle;
  g.updateMatrixWorld(true);
  const [left, right, front] = B.paint,
    pick = (test) => {
      let found;
      g.traverse((m) => {
        if (!found && m.isMesh && test(m.material)) found = m.material;
      });
      return found;
    };
  const frame = pick((m) => m.alphaTest > 0),
    rear = pick((m) => m.map && ![left, right, front, frame, B.within].includes(m));
  const pictures = new Map([
    [left.map, [6, 6, 4084, 545]],
    [right.map, [6, 563, 4084, 545]],
    [front.map, [6, 1120, 1700, 922]],
    [frame.map, [1718, 1120, 1480, 734]],
    [rear.map, [3210, 1120, 880, 922]],
    [B.within.map, [1718, 1868, 344, 172]],
  ]);
  const named = new Map([
    [left, "Livery"],
    [right, "Livery"],
    [front, "Livery"],
    [rear, "Livery"],
    [frame, "LiveryCut"],
    [B.within, "LiveryCut"],
    [B.glass, "Glass"],
    [B.screen, "Glass"],
    [B.seat, "Seat"],
    [B.fl, "Floor"],
    [B.ce, "Lining"],
    [B.cu, "Curtain"],
    [B.hl, "Lights"],
    [B.fog, "Amber"],
    [B.il, "Amber"],
    [B.tl, "RedLight"],
    [B.bl, "BrakeLight"],
    [B.lampM, "CabinLight"],
  ]);
  const slot = (m) => named.get(m) ?? SLOT_OF_COLOUR[m.color.getHexString()] ?? "Paint";
  B.hl.color.set(0xe8e6dc);
  B.lampM.color.set(0xe8e6dc);
  const at = (x, y, z) => new THREE.Matrix4().makeTranslation(x, y, z),
    hub = (i) => at(...B.wheels[i].getWorldPosition(new THREE.Vector3()).toArray());
  const door = new THREE.Box3().setFromObject(B.door),
    leaf = new THREE.Box3().setFromObject(B.leaf),
    moved = new Set();
  for (const o of [...B.wheels.map((w) => w.parent), B.sw, B.door, B.leaf]) o.traverse((m) => moved.add(m));
  const unity = (x, y, z) => [-x, y, z - middle].map((v) => Number(v.toFixed(3)) || 0);
  return {
    name: `SM_Vehicle_StateBus_${{ minnal: "Minnal", fast: "SuperFast", jet: "Jet", blue: "Blue", plain: "Plain" }[kind]}`,
    slot,
    sheet: { size: [4096, 2048], pictures },
    parts: [
      { name: "Body", source: g, origin: at(0, 0, 0), skip: moved },
      { name: "Wheel", source: B.wheels[0], origin: hub(0) },
      { name: "WheelFR", source: B.wheels[1], origin: hub(1) },
      { name: "WheelRear", source: B.wheels[2], origin: hub(2) },
      { name: "WheelRR", source: B.wheels[3], origin: hub(3) },
      { name: "SteeringWheel", source: B.sw, origin: B.sw.matrixWorld.clone() },
      { name: "Door", source: B.door, origin: at(door.max.x, door.min.y, door.max.z) },
      { name: "DoorLeaf", source: B.leaf, origin: at(leaf.max.x, leaf.min.y, leaf.max.z) },
    ],
    points: {
      halfBase: (FA - RA) / 2,
      wheelRadius: YR,
      headLightLeft: unity(0.82, 1.05, L / 2 + 0.12),
      headLightRight: unity(-0.82, 1.05, L / 2 + 0.12),
      driverSeat: unity(-0.72, 1.48, L / 2 - 1.35),
      driverEye: unity(-0.72, 2.18, L / 2 - 1.4),
      doorEntry: unity(W / 2 + 0.5, 0, L / 2 - 0.9),
      seats: B.seats.map((p) => unity(...p)),
    },
    clips: (root) => [
      bake(
        root,
        "Drive",
        2,
        Object.fromEntries(["Wheel", "WheelFR", "WheelRear", "WheelRR"].map((n) => [n, (t) => [(t / 2) * 2 * Math.PI, 0, 0]])),
      ),
      bake(root, "DoorOpen", 1.5, { Door: (t) => [0, (1.4 * (1 - Math.cos((Math.PI * t) / 1.5))) / 2, 0] }),
      bake(root, "SteerTurn", 3, { SteeringWheel: (t) => [0, 0, 2.5 * Math.sin((t / 3) * 2 * Math.PI)] }),
    ],
  };
}
