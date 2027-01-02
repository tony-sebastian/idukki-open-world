// The transformer of a village: 100 kVA on two posts 3 m apart. From above: the switch, the three fuses that drop out, the arrestors, then the tank with its
// fins on two channels, and at a man's height the box from which the low wires go.
import * as THREE from "three";
import { band, box, look, pin, post, put, rod } from "./electric_post.js";

const APART = 3.0;
const TANK = { wide: 0.95, high: 0.85, deep: 0.5, foot: 2.75 };
const PHASES = ["red", "yellow", "blue"];

function channel(group, y, z) {
  put(group, box(APART + 0.3, 0.1, 0.008, 0.002), look.iron, 0, y, z);
  for (const dy of [-0.046, 0.046]) put(group, box(APART + 0.3, 0.008, 0.05, 0.002), look.iron, 0, y + dy, z + Math.sign(z || 1) * 0.022);
}

function lead(group, points, material, radius = 0.012) {
  const curve = new THREE.CatmullRomCurve3(points.map((p) => new THREE.Vector3(...p)));
  group.add(new THREE.Mesh(new THREE.TubeGeometry(curve, 8 * points.length, radius, 6), material));
}

/** Insulators of several skirts, standing. Their top. */
function bushing(group, x, y, z, high, radius) {
  const outline = [new THREE.Vector2(0.001, high), new THREE.Vector2(radius * 0.5, high)];
  const skirts = Math.round(high / 0.045);
  for (let i = skirts; i > 0; i--)
    outline.push(new THREE.Vector2(radius, ((i - 0.35) * high) / skirts), new THREE.Vector2(radius * 0.55, ((i - 0.75) * high) / skirts));
  put(group, new THREE.LatheGeometry(outline.reverse(), 12), look.brown, x, y, z);
  put(group, rod(0.01, 0.07, 6), look.iron, x, y + high + 0.03, z);
  return [x, y + high + 0.06, z];
}

function tank(group) {
  const { wide, high, deep, foot } = TANK;
  const middle = foot + high / 2;
  put(group, box(wide, high, deep, 0.03), look.tank, 0, middle, 0);
  put(group, box(wide + 0.08, 0.025, deep + 0.08), look.tank, 0, foot + high, 0);
  for (let i = 0; i < 12; i++) {
    put(group, rod(0.01, 0.045, 6), look.iron, (i % 6) * 0.18 - 0.45, foot + high + 0.01, (i < 6 ? 1 : -1) * (deep / 2 + 0.02));
  }
  for (const side of [-1, 1]) {
    for (let i = 0; i < 8; i++)
      put(group, box(0.014, high * 0.72, 0.22, 0.004), look.tank, (i - 3.5) * 0.11, middle, side * (deep / 2 + 0.13));
    for (const y of [-0.3, 0.3]) put(group, rod(0.028, 0.84, 10).rotateZ(Math.PI / 2), look.tank, 0, middle + y, side * (deep / 2 + 0.06));
    put(group, box(0.05, 0.1, 0.1), look.iron, side * (wide / 2 + 0.02), foot + high - 0.12, 0);
  }
  // The vessel in which the oil rises when it is warm.
  put(group, rod(0.13, 0.75, 16).rotateZ(Math.PI / 2), look.tank, 0, foot + high + 0.52, -0.3);
  put(group, rod(0.016, 0.36, 8), look.tank, 0.2, foot + high + 0.25, -0.3);
  for (const x of [-0.28, 0.28]) put(group, box(0.03, 0.42, 0.03), look.iron, x, foot + high + 0.21, -0.3);
  put(group, box(0.16, 0.1, 0.004, 0.002), look.iron, -0.2, middle + 0.1, deep / 2 + 0.25);
  const upper = PHASES.map((_, i) => bushing(group, (i - 1) * 0.28, foot + high, 0.1, 0.3, 0.05));
  const lower = [...PHASES, "black"].map((_, i) => bushing(group, (i - 1.5) * 0.17, foot + high, -0.12, 0.1, 0.03));
  return { upper, lower };
}

/** A fuse that falls open when it has blown, slanting in its holder between two insulators. */
function dropOut(group, x, y) {
  put(group, rod(0.032, 0.34, 10), look.brown, x, y, 0.12);
  const tube = put(group, rod(0.014, 0.38, 8), look.red, x, y, 0.24);
  tube.rotation.x = 0.22;
  for (const dy of [-0.17, 0.17]) put(group, box(0.025, 0.02, 0.14, 0.003), look.iron, x, y + dy, 0.19);
}

function box100(group, leads) {
  const y = 1.35;
  put(group, box(0.95, 0.85, 0.32, 0.015), look.tank, 0, y, 0.12);
  put(group, box(1.02, 0.03, 0.4), look.tank, 0, y + 0.44, 0.13);
  for (const x of [-0.235, 0.235]) put(group, box(0.45, 0.78, 0.012), look.tank, x, y, 0.286);
  for (const x of [-0.02, 0.02]) put(group, box(0.015, 0.12, 0.02), look.iron, x, y, 0.3);
  put(group, box(0.2, 0.15, 0.004, 0.002), look.red, 0.235, y + 0.18, 0.294); // the danger plate: the game puts its picture there
  channel(group, y - 0.47, 0.02);
  leads.forEach((from, i) => {
    const x = (i - 1.5) * 0.045;
    const down = -TANK.wide / 2 - 0.24 + x; // side by side down past the tank, then under it to the box
    const over = from[1] + 0.05 + (3 - i) * 0.03;
    const way = [
      from,
      [from[0], over, -0.14],
      [from[0] - 0.05, over, -0.2 - i * 0.03],
      [down + 0.1, over - 0.04, -0.2 - i * 0.03],
      [down, over - 0.2, -0.2],
    ];
    lead(
      group,
      [
        ...way,
        [down, 3.2, -0.18],
        [down, 2.55, -0.1],
        [down + 0.1, 2.25, 0],
        [x * 2 - 0.1, 2.1, 0.06],
        [x * 2, y + 0.62, 0.1],
        [x * 2, y + 0.4, 0.1],
      ],
      look[[...PHASES, "black"][i]],
      0.014,
    );
  });
}

/** The iron fence of the board round it, with its gate in front: angle posts, two rails and bars a child cannot put its head through. */
function fence(group) {
  const [wide, deep, high] = [3.7, 1.8, 1.75];
  const bar = new THREE.BoxGeometry(0.014, high - 0.1, 0.014);
  const side = (length, turn, x, z) => {
    const one = new THREE.Group();
    for (const y of [0.18, high - 0.14]) put(one, new THREE.BoxGeometry(length, 0.035, 0.035), look.iron, 0, y, 0);
    const bars = Math.round(length / 0.115);
    for (let i = 1; i < bars; i++) put(one, bar, look.iron, (i / bars - 0.5) * length, high / 2 + 0.05, 0);
    one.rotation.y = turn;
    one.position.set(x, 0, z);
    group.add(one);
  };
  for (const z of [-1, 1]) side(wide, 0, 0, (z * deep) / 2);
  for (const x of [-1, 1]) side(deep, Math.PI / 2, (x * wide) / 2, 0);
  for (const x of [-wide / 2, -0.5, 0.5, wide / 2])
    for (const z of [-deep / 2, deep / 2]) put(group, new THREE.BoxGeometry(0.05, high + 0.5, 0.05), look.iron, x, high / 2 - 0.2, z);
  put(group, box(0.26, 0.2, 0.004, 0.002), look.red, 0, 1.2, deep / 2 + 0.012); // the danger plate on the gate
  put(group, box(0.05, 0.07, 0.03), look.iron, 0.46, 0.95, deep / 2 + 0.02); // its lock
}

/** Builds it into a group. Where the wires of 11,000 volts arrive and the cables to the first post of low wires leave. */
export function transformer(scene, measures) {
  let high = 0;
  for (const side of [-1, 1]) {
    const one = post(measures);
    high = one.high;
    one.group.position.x = (side * APART) / 2;
    for (const y of [1.0, 2.7, 4.6, 5.5, high - 0.35]) band(one.group, y, one.at(y), measures.thick);
    scene.add(one.group);
  }
  for (const z of [-0.2, 0.2]) channel(scene, TANK.foot - 0.06, z);
  for (const y of [4.6, 5.5, high - 0.35]) channel(scene, y, 0.1);
  const { upper, lower } = tank(scene);
  const arrive = {};
  PHASES.forEach((phase, i) => {
    const x = (i - 1) * 0.9;
    const top = pin(scene, x, high - 0.3, 0.1);
    arrive[["HighLeft", "HighTop", "HighRight"][2 - i]] = top;
    const blade = bushing(scene, x, 5.55, 0.1, 0.22, 0.05);
    dropOut(scene, x, 4.85);
    bushing(scene, x + 0.22, 4.3, 0.1, 0.24, 0.035); // the arrestor
    lead(scene, [top, [x + 0.05, high - 0.5, 0.2], [x, 6.0, 0.16], blade], look.iron, 0.006);
    lead(scene, [blade, [x, 5.4, 0.3], [x, 5.08, 0.24]], look.iron, 0.006);
    lead(scene, [[x, 4.66, 0.24], [x * 0.7, 4.3, 0.26], [upper[i][0], upper[i][1] + 0.1, 0.14], upper[i]], look[phase], 0.01);
  });
  put(scene, rod(0.018, 3.0, 8).rotateZ(Math.PI / 2), look.iron, 0, 5.9, 0.1); // the bar that turns all three blades
  put(scene, rod(0.014, 4.6, 8), look.iron, APART / 2 - 0.1, 3.5, 0.14); // and the rod to the handle below
  put(scene, box(0.03, 0.03, 0.3), look.iron, APART / 2 - 0.1, 1.2, 0.26);
  box100(scene, lower);
  fence(scene);
  return { ...arrive, LowLeaves: [-0.55, 0.9, 0.1] };
}
