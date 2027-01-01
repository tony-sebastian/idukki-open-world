// The shortest whole example: a wooden hand cart of the bazaar, with two wheels that turn. Copy it to begin a new model.
// Metres, +Y up, +Z front, +X the model's left, ground at y = 0, origin where the game wants it (here under the axle).
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { bake } from "../lib/kit.js";

const RADIUS = 0.34;
const HALF_TRACK = 0.52;
const wood = new THREE.MeshStandardMaterial({ color: 0x8a5f38, roughness: 0.8 });
const paint = new THREE.MeshStandardMaterial({ color: 0x2f6f8f, roughness: 0.5 });
const rubber = new THREE.MeshStandardMaterial({ color: 0x17181a, roughness: 0.9 });
const metal = new THREE.MeshStandardMaterial({ color: 0x9a9da0, roughness: 0.4, metalness: 0.8 });
// The names that Unity sees: one for each thing that is painted alike.
const slots = new Map([
  [wood, "Wood"],
  [paint, "Paint"],
  [rubber, "Rubber"],
  [metal, "Metal"],
]);

const put = (group, geometry, material, x, y, z) => {
  const mesh = new THREE.Mesh(geometry, material);
  mesh.position.set(x, y, z);
  group.add(mesh);
  return mesh;
};
/** Edges are never perfectly sharp: a small round edge catches the light. */
const box = (x, y, z, r = 0.008) => new RoundedBoxGeometry(x, y, z, 2, r);

function wheel() {
  const g = new THREE.Group();
  put(g, new THREE.TorusGeometry(RADIUS - 0.022, 0.022, 10, 40).rotateY(Math.PI / 2), rubber, 0, 0, 0);
  put(g, new THREE.TorusGeometry(RADIUS - 0.05, 0.012, 8, 40).rotateY(Math.PI / 2), metal, 0, 0, 0);
  put(g, new THREE.CylinderGeometry(0.035, 0.035, 0.09, 16).rotateZ(Math.PI / 2), metal, 0, 0, 0);
  for (let i = 0; i < 12; i++) {
    const spoke = put(g, new THREE.CylinderGeometry(0.004, 0.004, RADIUS - 0.08, 6), metal, 0, 0, 0);
    spoke.geometry.translate(0, (RADIUS - 0.08) / 2 + 0.03, 0);
    spoke.rotation.x = (i / 12) * 2 * Math.PI;
  }
  return g;
}

function body() {
  const g = new THREE.Group();
  for (let i = 0; i < 7; i++) put(g, box(0.118, 0.022, 1.5), wood, (i - 3) * 0.124, 0.62, 0); // boards, with gaps between them
  for (const z of [-0.6, 0, 0.6]) put(g, box(0.88, 0.05, 0.05), wood, 0, 0.585, z);
  for (const x of [-0.43, 0.43]) {
    put(g, box(0.035, 0.14, 1.5), paint, x, 0.7, 0);
    put(g, box(0.045, 0.05, 2.3), paint, x, 0.555, -0.35); // the shafts run on behind, to the one who pushes
    put(g, box(0.05, 0.25, 0.09), metal, x, 0.44, 0);
  }
  put(g, new THREE.CylinderGeometry(0.018, 0.018, 0.96, 14).rotateZ(Math.PI / 2), metal, 0, 0.555, -1.46);
  put(g, new THREE.CylinderGeometry(0.014, 0.014, 2 * HALF_TRACK, 12).rotateZ(Math.PI / 2), metal, 0, RADIUS, 0);
  for (const x of [-0.38, 0.38]) put(g, box(0.045, 0.55, 0.045), wood, x, 0.275, 0.66); // two legs to stand on
  return g;
}

/** What page.html asks for: the parts that move on their own, each with the place of its hinge or hub, and the names of the materials. */
export async function build() {
  const at = (x, y, z) => new THREE.Matrix4().makeTranslation(x, y, z);
  const scene = new THREE.Group();
  const whole = body();
  const wheels = [1, -1].map((side) => {
    const w = wheel();
    w.position.set(side * HALF_TRACK, RADIUS, 0);
    return w;
  });
  scene.add(whole, ...wheels);
  return {
    name: "SM_Prop_HandCart_A",
    slot: (material) => slots.get(material),
    parts: [
      { name: "Body", source: whole, origin: at(0, 0, 0) },
      { name: "Wheel", source: wheels[0], origin: at(HALF_TRACK, RADIUS, 0) },
      { name: "WheelFR", source: wheels[1], origin: at(-HALF_TRACK, RADIUS, 0) },
    ],
    points: { wheelRadius: RADIUS, hands: [0, 0.555, -1.46] },
    clips: (root) => {
      const roll = (t) => [Math.PI * t, 0, 0];
      return [bake(root, "Roll", 2, { Wheel: roll, WheelFR: roll })];
    },
  };
}
