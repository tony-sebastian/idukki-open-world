// What every file of the motorcycle needs: its measures, its materials and the shapes it is put together from.
// Metres, front +Z, left side +X, ground y = 0, origin midway between the axles.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";

export const FRONT = 0.685; // wheelbase 1.37 (docs/BACKLOG.md N46: published measures of the 350 of 2011)
export const REAR = -0.685;
export const RADIUS = 0.325; // 3.25-19
export const RAKE = THREE.MathUtils.degToRad(27);
/** A point on the axis the front turns round, and that axis. */
export const HEAD = new THREE.Vector3(0, 0.9, 0.33);

const std = (color, roughness, metalness = 0) => new THREE.MeshStandardMaterial({ color, roughness, metalness });
export const paint = std(0x060607, 0.14);
export const gold = std(0xc79a3a, 0.35, 0.5);
export const rubber = std(0x131415, 0.85);
export const chrome = std(0xd9dcdf, 0.1, 1);
export const metal = std(0xa9acaf, 0.34, 0.85);
export const dark = std(0x101113, 0.5, 0.2);
export const leather = std(0x0c0c0e, 0.42);
export const lens = std(0xe9eef0, 0.06, 0.2);
export const amber = std(0xe07a12, 0.2);
export const red = std(0x9c0b0b, 0.18);
export const mirror = std(0xb9c6cf, 0.03, 1);

/** The same for thin sheets, which are seen from both sides. */
const bothSides = (material) => Object.assign(material.clone(), { side: THREE.DoubleSide });
export const paintSheet = bothSides(paint);
export const chromeSheet = bothSides(chrome);

const slots = new Map([
  [paint, "Paint"],
  [paintSheet, "Paint"],
  [chromeSheet, "Rim"],
  [gold, "Stripe"],
  [rubber, "Rubber"],
  [chrome, "Rim"],
  [metal, "Metal"],
  [dark, "Dark"],
  [leather, "Seat"],
  [lens, "Lights"],
  [amber, "Amber"],
  [red, "RedLight"],
  [mirror, "Mirror"],
]);
export const slotOf = (material) => slots.get(material) ?? "Livery";

export const at = (x, y, z) => new THREE.Vector3(x, y, z);
export function put(group, geometry, material, x = 0, y = 0, z = 0) {
  const mesh = new THREE.Mesh(geometry, material);
  mesh.position.set(x, y, z);
  group.add(mesh);
  return mesh;
}
export const box = (x, y, z, r = 0.004, n = 2) => new RoundedBoxGeometry(x, y, z, n, Math.min(r, x / 2, y / 2, z / 2));
export const sphere = (r, w = 20, h = 14) => new THREE.SphereGeometry(r, w, h);

/** A bent pipe through points. */
export function pipe(group, points, r, material, bends = 26, sides = 9, closed = false) {
  const way = new THREE.CatmullRomCurve3(
    points.map((p) => at(...p)),
    closed,
    "centripetal",
  );
  return put(group, new THREE.TubeGeometry(way, bends, r, sides, closed), material);
}

/** A straight rod from a to b, thicker or thinner at its end if wanted. */
export function rod(group, a, b, r, material, sides = 12, end = r) {
  const from = at(...a);
  const way = at(...b).sub(from);
  const mesh = put(group, new THREE.CylinderGeometry(end, r, way.length(), sides), material);
  mesh.position.copy(from).addScaledVector(way, 0.5);
  mesh.quaternion.setFromUnitVectors(at(0, 1, 0), way.normalize());
  return mesh;
}

/** A turned shape round an axis that runs along `axis` ("x", "y" or "z"); profile: [radius, place along the axis]. */
export function turned(profile, sides = 32, axis = "x") {
  const g = new THREE.LatheGeometry(
    profile.map((p) => new THREE.Vector2(...p)),
    sides,
  );
  if (axis === "x") g.rotateZ(-Math.PI / 2);
  if (axis === "z") g.rotateX(Math.PI / 2);
  return g;
}

const smooth = (keys, u) => {
  const n = keys.length - 1;
  let i = 0;
  while (i < n - 1 && u > keys[i + 1][0]) i++;
  const k = (j) => keys[Math.max(0, Math.min(n, j))];
  const t = (u - k(i)[0]) / (k(i + 1)[0] - k(i)[0]);
  const slope = (j) => (k(j + 1)[1] - k(j - 1)[1]) / (k(j + 1)[0] - k(j - 1)[0]);
  const wide = k(i + 1)[0] - k(i)[0];
  const [a, b, ma, mb] = [k(i)[1], k(i + 1)[1], slope(i) * wide, slope(i + 1) * wide];
  return (2 * t ** 3 - 3 * t ** 2 + 1) * a + (t ** 3 - 2 * t ** 2 + t) * ma + (-2 * t ** 3 + 3 * t ** 2) * b + (t ** 3 - t ** 2) * mb;
};
/** One of the measures of a body along its length: keys of [0 to 1, value]. */
export const along = (values, places) => (u) =>
  smooth(
    places.map((p, i) => [p, values[i]]),
    u,
  );

/**
 * A swollen body drawn along z from `z0` to `z1`: half its width, its top and its bottom at every place, and how square its section is.
 * `sunk(z)`: how far its upper skin is drawn in there, as by a seam. Returns the shape, and `side(z, y)`: how far out its skin is there.
 */
export function swollen({ z0, z1, wide, top, bottom, square = 2.5, rows = 44, round = 40, sunk = () => 0 }) {
  const P = [];
  const I = [];
  const row = (u) => ({ w: wide(u), mid: (top(u) + bottom(u)) / 2, h: (top(u) - bottom(u)) / 2, z: z0 + (z1 - z0) * u });
  for (let j = 0; j <= rows; j++) {
    const u = (1 - Math.cos((Math.PI * j) / rows)) / 2;
    const s = row(u);
    const shut = j === 0 || j === rows ? 0 : 1;
    for (let i = 0; i <= round; i++) {
      const a = (2 * Math.PI * i) / round;
      const pow = (v) => Math.sign(v) * Math.abs(v) ** (2 / square);
      const less = 1 - (sunk(s.z) * Math.max(0, Math.sin(a) * 0.7 + 0.3)) / s.h;
      P.push(s.w * pow(Math.cos(a)) * shut * less, s.mid + s.h * pow(Math.sin(a)) * shut * less, s.z);
    }
  }
  const n = round + 1;
  for (let j = 0; j < rows; j++)
    for (let i = 0; i < round; i++) {
      const a = j * n + i;
      I.push(a, a + 1, a + n, a + 1, a + n + 1, a + n);
    }
  const g = new THREE.BufferGeometry();
  g.setAttribute("position", new THREE.Float32BufferAttribute(P, 3));
  g.setIndex(z1 > z0 ? I : I.reverse());
  g.computeVertexNormals();
  const side = (z, y) => {
    const s = row((z - z0) / (z1 - z0));
    return s.w * Math.max(0, 1 - Math.abs((y - s.mid) / s.h) ** square) ** (1 / square);
  };
  return { geometry: g, side };
}

/** The outline round some circles in one plane ([z, y, r]), as a chain would lie round them. */
export function round(circles, grow = 0) {
  const points = [];
  for (const [z, y, r] of circles)
    for (let i = 0; i < 48; i++)
      points.push([z + (r + grow) * Math.cos((i * Math.PI) / 24), y + (r + grow) * Math.sin((i * Math.PI) / 24)]);
  points.sort((a, b) => a[0] - b[0] || a[1] - b[1]);
  const cross = (o, a, b) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]);
  const half = (list) => {
    const hull = [];
    for (const p of list) {
      while (hull.length > 1 && cross(hull.at(-2), hull.at(-1), p) <= 1e-9) hull.pop();
      hull.push(p);
    }
    return hull.slice(0, -1);
  };
  return [...half(points), ...half(points.reverse())];
}

/** A plate cut to an outline of [z, y], from x = a to x = b, its edge rounded by `soft`. */
export function plate(outline, a, b, soft = 0.006, steps = 3) {
  const shape = new THREE.Shape(outline.map(([z, y]) => new THREE.Vector2(-z, y)));
  const g = new THREE.ExtrudeGeometry(shape, {
    depth: b - a - 2 * soft,
    bevelEnabled: soft > 0,
    bevelSize: soft,
    bevelThickness: soft,
    bevelSegments: steps,
    bevelOffset: -soft,
  });
  g.translate(0, 0, a + soft);
  return g.rotateY(Math.PI / 2);
}
