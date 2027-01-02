// The state buses of Kerala, built in code; photographs were only looked at: the Minnal and the Super Fast.
// Metres, front +Z, left (door) side +X, ground y = 0. First made for the Minnal reel, 2027-01-01.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { bake } from "../lib/kit.js";
import { back } from "./state_bus/back.js";
import { door } from "./state_bus/door.js";
import { grille, headLamps, mirrors } from "./state_bus/front.js";
import { cabin, floor, seats } from "./state_bus/inside.js";
import { K, write } from "./state_bus/livery.js";
import { FA, L, loadFonts, RA, std, W, YR } from "./state_bus/measures.js";
import { bodyShell, glass } from "./state_bus/shell.js";
import { wheels } from "./state_bus/wheels.js";
import { windows } from "./state_bus/windows.js";

/** All of it in one group; B keeps what moves, shines or is asked for afterwards. */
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
  const bus = { q, g, B, fast, k, add, bx, dk, blk, pil, body, chr, pm };
  for (const part of [bodyShell, glass, windows, door, wheels, floor, seats, cabin, headLamps, grille, mirrors, back]) part(bus);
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
