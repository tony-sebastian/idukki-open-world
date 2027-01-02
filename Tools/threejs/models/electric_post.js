// Posts of the electricity board as they stand along a Kerala village road: of concrete, cast in a mould, narrow across the line and broad along it.
//   --set kind=low          8 m: three phases, the street lamps' wire and the neutral one, one under another on reels
//   --set kind=high         9 m: 11,000 volts on three pins at the top, the low wires below
//   --set kind=transformer  two posts 3 m apart with the transformer between them
// Metres, +Y up, the line runs along Z, ground at y = 0. Measures: the board's own tenders (docs/BACKLOG.md, N44).
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { transformer } from "./electric_post_transformer.js";

export const IN_GROUND = 1.5;
const LOW = { length: 8, top: 0.145, foot: 0.29, thick: 0.09 };
const HIGH = { length: 9, top: 0.16, foot: 0.33, thick: 0.11 };
const LOW_WIRES = ["R", "Y", "B", "Lamp", "N"];
const LOW_STEP = 0.3;

const metal = (color, roughness = 0.55, metalness = 0.7) => new THREE.MeshStandardMaterial({ color, roughness, metalness });
export const look = {
  concrete: new THREE.MeshStandardMaterial({ color: 0x9c978c, roughness: 0.95 }),
  iron: metal(0x8b8f92),
  brown: new THREE.MeshStandardMaterial({ color: 0x4a2014, roughness: 0.22 }), // glazed porcelain
  tank: new THREE.MeshStandardMaterial({ color: 0x8e979b, roughness: 0.5, metalness: 0.2 }),
  red: new THREE.MeshStandardMaterial({ color: 0xb3261e, roughness: 0.6 }),
  yellow: new THREE.MeshStandardMaterial({ color: 0xd9a514, roughness: 0.6 }),
  blue: new THREE.MeshStandardMaterial({ color: 0x24509c, roughness: 0.6 }),
  black: new THREE.MeshStandardMaterial({ color: 0x17181a, roughness: 0.7 }),
};
const slots = new Map([
  [look.concrete, "Concrete"],
  [look.iron, "Metal"],
  [look.brown, "Porcelain"],
  [look.tank, "Paint"],
  [look.red, "LeadRed"],
  [look.yellow, "LeadYellow"],
  [look.blue, "LeadBlue"],
  [look.black, "Rubber"],
]);

export const put = (group, geometry, material, x, y, z) => {
  const mesh = new THREE.Mesh(geometry, material);
  mesh.position.set(x, y, z);
  group.add(mesh);
  return mesh;
};
export const box = (x, y, z, r = 0.006) => new RoundedBoxGeometry(x, y, z, 1, r);
export const rod = (radius, length, sides = 10) => new THREE.CylinderGeometry(radius, radius, length, sides);

/** A post: it narrows to the top, its edges are broken, and a hollow runs up both broad sides, as the mould leaves it. */
export function post({ length, top, foot, thick }) {
  const group = new THREE.Group();
  const high = length - IN_GROUND;
  const at = (y) => foot + ((top - foot) * (y + IN_GROUND)) / length;
  const low = at(-0.3);
  const shape = new THREE.Shape();
  const edge = 0.012;
  const half = thick / 2;
  const outline = [
    [-half + edge, -0.5],
    [half - edge, -0.5],
    [half, -0.5 + edge * 4],
    [half, -0.2],
    [half - 0.016, -0.14],
    [half - 0.016, 0.14],
    [half, 0.2],
    [half, 0.5 - edge * 4],
    [half - edge, 0.5],
    [-half + edge, 0.5],
    [-half, 0.5 - edge * 4],
    [-half, 0.2],
    [-half + 0.016, 0.14],
    [-half + 0.016, -0.14],
    [-half, -0.2],
    [-half, -0.5 + edge * 4],
  ];
  outline.forEach(([x, z], i) => {
    if (i) shape.lineTo(x, z);
    else shape.moveTo(x, z);
  });
  const body = new THREE.ExtrudeGeometry(shape, { depth: high + 0.3, bevelEnabled: false, steps: 1 }).rotateX(-Math.PI / 2);
  const p = body.attributes.position;
  for (let i = 0; i < p.count; i++) p.setZ(i, p.getZ(i) * (p.getY(i) > 1 ? at(high) : low));
  body.computeVertexNormals();
  put(group, body, look.concrete, 0, -0.3, 0);
  return { group, high, at };
}

/** A wire held at the side of the post: a reel of porcelain in an iron bracket. Where the wire lies in it. */
function reel(group, x, y) {
  put(group, box(0.05, 0.13, 0.04), look.iron, x - 0.035, y, 0);
  for (const dy of [-0.055, 0.055]) put(group, box(0.1, 0.006, 0.035, 0.002), look.iron, x + 0.03, y + dy, 0);
  put(group, rod(0.007, 0.14, 6), look.iron, x + 0.055, y, 0);
  const profile = [
    [0.012, -0.045],
    [0.036, -0.045],
    [0.04, -0.03],
    [0.022, -0.008],
    [0.022, 0.008],
    [0.04, 0.03],
    [0.036, 0.045],
    [0.012, 0.045],
  ];
  put(
    group,
    new THREE.LatheGeometry(
      profile.map(([r, h]) => new THREE.Vector2(r, h)),
      12,
    ),
    look.brown,
    x + 0.055,
    y,
    0,
  );
  return [x + 0.055 + 0.026, y, 0];
}

/** An insulator that stands on its pin: three skirts, one under another. Where the wire lies on it. */
export function pin(group, x, y, z = 0) {
  put(group, rod(0.01, 0.18, 6), look.iron, x, y + 0.06, z);
  const skirts = [
    [0.0, 0.3],
    [0.03, 0.3],
    [0.042, 0.285],
    [0.036, 0.265],
    [0.06, 0.245],
    [0.085, 0.205],
    [0.05, 0.205],
    [0.068, 0.165],
    [0.042, 0.165],
    [0.05, 0.12],
    [0.02, 0.12],
  ];
  put(group, new THREE.LatheGeometry(skirts.map(([r, h]) => new THREE.Vector2(r, h)).reverse(), 14), look.brown, x, y, z);
  return [x, y + 0.305, z];
}

/** An iron band round the post, with its bolts. */
export function band(group, y, along, thick) {
  put(group, box(thick + 0.016, 0.05, along + 0.016, 0.004), look.iron, 0, y, 0);
  for (const z of [-along / 2 + 0.03, along / 2 - 0.03]) put(group, rod(0.01, thick + 0.07, 6).rotateZ(Math.PI / 2), look.iron, 0, y, z);
}

function lowWires(group, side, top, at, thick) {
  const points = {};
  LOW_WIRES.forEach((name, i) => {
    const y = top - i * LOW_STEP;
    band(group, y, at(y), thick);
    points[name] = reel(group, side * (thick / 2 + 0.05), y);
  });
  return points;
}

/** The V of angle iron that carries the two outer wires of 11,000 volts, and the pin at the very top. */
function highWires(group, high, at, thick) {
  const foot = high - 0.62;
  band(group, foot, at(foot), thick);
  const arm = new THREE.Vector2(0.53, 0.46);
  for (const side of [-1, 1]) {
    for (const flange of [
      [0.065, 0.006],
      [0.006, 0.065],
    ]) {
      const beam = put(
        group,
        box(arm.length(), flange[0], flange[1], 0.002),
        look.iron,
        (side * arm.x) / 2,
        foot + arm.y / 2,
        at(foot) / 2 + 0.01,
      );
      beam.rotation.z = side * Math.atan2(arm.y, arm.x);
    }
  }
  band(group, high - 0.1, at(high), thick);
  put(group, box(0.05, 0.3, 0.008, 0.002), look.iron, 0, high, at(high) / 2 + 0.012);
  const z = at(foot) / 2 + 0.01;
  return {
    HighLeft: pin(group, arm.x, foot + arm.y, z),
    HighTop: pin(group, 0, high + 0.12, at(high) / 2 + 0.012),
    HighRight: pin(group, -arm.x, foot + arm.y, z),
  };
}

/** What every post wears: its number in white paint is a picture of the game's; here the earth wire and the step where creepers are kept off. */
function small(group, high, at, thick) {
  put(group, rod(0.004, high - 0.5, 5), look.iron, thick / 2 + 0.006, (high - 0.5) / 2, at(1) / 2 - 0.05);
  for (let y = 0.8; y < high - 1; y += 1.3) band(group, y, at(y) + 0.002, thick * 0.96);
}

export async function build(options = {}) {
  const kind = options.kind ?? "low";
  const scene = new THREE.Group();
  let points = {};
  if (kind === "transformer") {
    points = transformer(scene, HIGH);
  } else {
    const measures = kind === "high" ? HIGH : LOW;
    const { group, high, at } = post(measures);
    scene.add(group);
    points = kind === "high" ? highWires(group, high, at, measures.thick) : {};
    Object.assign(points, lowWires(group, 1, kind === "high" ? high - 1.9 : high - 0.25, at, measures.thick));
    small(group, high, at, measures.thick);
  }
  const name = { low: "Low", high: "High", transformer: "Transformer" }[kind];
  return {
    name: `SM_Prop_ElectricPost_${name}`,
    slot: (material) => slots.get(material),
    parts: [{ name: "Body", source: scene, origin: new THREE.Matrix4() }],
    points,
  };
}
