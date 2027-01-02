// The two spoked wheels and the mudguards.
import * as THREE from "three";
import { chrome, dark, metal, put, RADIUS, rod, rubber, turned } from "./shared.js";

const TYRE = [
  [0.243, -0.03],
  [0.262, -0.039],
  [0.285, -0.042],
  [0.305, -0.036],
  [0.317, -0.024],
  [0.322, -0.014],
  [0.3185, -0.012],
  [0.3185, -0.009],
  [0.3245, -0.007],
  [0.3245, 0.007],
  [0.3185, 0.009],
  [0.3185, 0.012],
  [0.322, 0.014],
  [0.317, 0.024],
  [0.305, 0.036],
  [0.285, 0.042],
  [0.262, 0.039],
  [0.243, 0.03],
];
const RIM = [
  [0.226, 0],
  [0.229, -0.016],
  [0.24, -0.027],
  [0.252, -0.031],
  [0.254, -0.034],
  [0.249, -0.036],
  [0.236, -0.033],
  [0.222, -0.02],
  [0.218, 0],
  [0.222, 0.02],
  [0.236, 0.033],
  [0.249, 0.036],
  [0.254, 0.034],
  [0.252, 0.031],
  [0.24, 0.027],
  [0.229, 0.016],
  [0.226, 0],
];

function lugs(group) {
  const notch = new THREE.BoxGeometry(0.014, 0.006, 0.011);
  for (let i = 0; i < 52; i++)
    for (const side of [-1, 1]) {
      const a = ((i + (side > 0 ? 0.5 : 0)) / 52) * 2 * Math.PI;
      const lug = put(group, notch, rubber, side * 0.0265, Math.cos(a) * 0.3165, Math.sin(a) * 0.3165);
      lug.rotation.set(a, 0, -side * 0.55, "XYZ");
    }
}

function spokes(group, hub, half) {
  for (let i = 0; i < 40; i++) {
    const side = i % 2 ? 1 : -1;
    const lean = i % 4 < 2 ? 1 : -1;
    const a = (i / 40) * 2 * Math.PI;
    const b = a + lean * 0.62;
    rod(
      group,
      [side * half, hub * Math.cos(b), hub * Math.sin(b)],
      [side * 0.004, 0.226 * Math.cos(a), 0.226 * Math.sin(a)],
      0.0017,
      chrome,
      5,
    );
  }
}

/** A wheel round its own axle. The drum of the brake is on the left; behind, the sprocket too. */
export function wheel(driven) {
  const g = new THREE.Group();
  put(g, turned(TYRE, 72), rubber);
  put(g, turned(RIM, 72), chrome);
  lugs(g);
  const drum = driven ? 0.082 : 0.092;
  spokes(g, drum, 0.045);
  put(
    g,
    turned(
      [
        [0.014, -0.062],
        [0.034, -0.06],
        [0.04, -0.046],
        [drum, -0.05],
        [drum + 0.004, -0.044],
        [drum - 0.004, -0.038],
        [drum - 0.004, 0.04],
        [drum + 0.004, 0.046],
        [drum - 0.002, 0.054],
        [0.05, 0.062],
        [0.02, 0.066],
        [0.014, 0.066],
      ],
      48,
    ),
    metal,
  );
  for (let i = 0; i < 4; i++)
    put(
      g,
      turned(
        [
          [drum - 0.004, -0.0025 + i * 0.018 - 0.027],
          [drum + 0.003, i * 0.018 - 0.027],
          [drum - 0.004, 0.0025 + i * 0.018 - 0.027],
        ],
        48,
      ),
      metal,
    );
  if (driven) sprocket(g);
  return g;
}

function sprocket(group) {
  const teeth = 38;
  const shape = new THREE.Shape();
  for (let i = 0; i < teeth * 2; i++) {
    const r = i % 2 ? 0.096 : 0.089;
    const a = (i / (teeth * 2)) * 2 * Math.PI;
    shape[i ? "lineTo" : "moveTo"](r * Math.cos(a), r * Math.sin(a));
  }
  shape.holes.push(new THREE.Path().absarc(0, 0, 0.06, 0, 2 * Math.PI, true));
  put(group, new THREE.ExtrudeGeometry(shape, { depth: 0.005, bevelEnabled: false }).rotateY(Math.PI / 2), dark, 0.068, 0, 0);
}

/** A mudguard: an arc of radius `r` round the axle, from `a0` to `a1` (degrees, 0 is forwards, 90 up), its edges drawn down by `deep`. */
export function guard(r, a0, a1, half, deep, flare = 0) {
  const long = 56;
  const wide = 14;
  const P = [];
  const I = [];
  for (let j = 0; j <= long; j++) {
    const u = j / long;
    const a = THREE.MathUtils.degToRad(a0 + (a1 - a0) * u);
    const end = Math.min(1, Math.min(u, 1 - u) / 0.035);
    const narrow = 1 - 0.45 * (1 - Math.sqrt(1 - (1 - end) ** 2));
    for (let i = 0; i <= wide; i++) {
      const s = (i / wide) * 2 - 1;
      const down = deep * Math.abs(s) ** 2.6;
      const out = r + flare * u ** 3 - down;
      P.push(s * half * narrow, out * Math.sin(a), out * Math.cos(a));
    }
  }
  const n = wide + 1;
  for (let j = 0; j < long; j++)
    for (let i = 0; i < wide; i++) {
      const a = j * n + i;
      I.push(a, a + n, a + 1, a + 1, a + n, a + n + 1);
    }
  const g = new THREE.BufferGeometry();
  g.setAttribute("position", new THREE.Float32BufferAttribute(P, 3));
  g.setIndex(I);
  g.computeVertexNormals();
  return g;
}

export const CLEAR = RADIUS + 0.032;
