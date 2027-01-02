// The black single of 2010 to 2015 that stands before half the houses of the hills. Photographs were only looked at; the measures are published ones (docs/VEHICLES.md).
// Without the maker's name or badge. Metres, front +Z, left side +X, ground y = 0, origin midway between the axles.
import * as THREE from "three";
import { bake } from "../lib/kit.js";
import { engine, KICK, kick } from "./motorcycle/engine.js";
import { STAND, stand } from "./motorcycle/fittings.js";
import { frame } from "./motorcycle/frame.js";
import { legs, steering } from "./motorcycle/front.js";
import { FRONT, HEAD, put, RADIUS, RAKE, REAR, slotOf } from "./motorcycle/shared.js";
import { wheel } from "./motorcycle/wheels.js";

const drawn = (w, h, draw) => {
  const canvas = Object.assign(document.createElement("canvas"), { width: w, height: h });
  draw(canvas.getContext("2d"), w, h);
  const map = new THREE.CanvasTexture(canvas);
  map.colorSpace = THREE.SRGBColorSpace;
  return new THREE.MeshStandardMaterial({ map, roughness: 0.35 });
};

// The needle lies apart in the game (a Dial); here is only the face: 0 at the left below, 160 at the right below.
const face = (x, w) => {
  x.translate(w / 2, w / 2);
  x.fillStyle = "#f1efe6";
  x.beginPath();
  x.arc(0, 0, w / 2, 0, 7);
  x.fill();
  x.strokeStyle = x.fillStyle = "#15171a";
  x.textAlign = "center";
  x.textBaseline = "middle";
  x.font = `${w * 0.09}px SansB`;
  for (let v = 0; v <= 160; v += 5) {
    const a = THREE.MathUtils.degToRad(135 + (v / 160) * 270);
    const long = v % 20 ? 0.05 : 0.09;
    x.lineWidth = w * (v % 20 ? 0.006 : 0.012);
    x.beginPath();
    x.moveTo(Math.cos(a) * w * 0.46, Math.sin(a) * w * 0.46);
    x.lineTo(Math.cos(a) * w * (0.46 - long), Math.sin(a) * w * (0.46 - long));
    x.stroke();
    if (v % 20 === 0) x.fillText(String(v), Math.cos(a) * w * 0.3, Math.sin(a) * w * 0.3);
  }
  x.font = `${w * 0.06}px SansB`;
  x.fillText("km/h", 0, w * 0.17);
};

// "KL 00" is given to no district: nobody's number.
const number = (lines) => (x, w, h) => {
  x.fillStyle = "#f4f4f0";
  x.fillRect(0, 0, w, h);
  x.strokeStyle = x.fillStyle = "#111214";
  x.lineWidth = h * 0.03;
  x.strokeRect(h * 0.04, h * 0.04, w - h * 0.08, h - h * 0.08);
  x.textAlign = "center";
  x.textBaseline = "middle";
  const high = (h * 0.8) / lines.length;
  x.font = `${high * 0.92}px Anton`;
  lines.forEach((line, i) => {
    x.fillText(line, w / 2, h * 0.12 + high * (i + 0.5), w * 0.88);
  });
};

async function fonts() {
  for (const [name, file] of [
    ["SansB", "ArchivoBlack"],
    ["Anton", "Anton"],
  ]) {
    const font = new FontFace(name, `url(./fonts/${file}.ttf)`);
    await font.load();
    document.fonts.add(font);
  }
}

function pictures() {
  const all = {
    dial: drawn(512, 512, face),
    plate: drawn(512, 256, number(["KL 00 G", "2011"])),
    back: drawn(512, 256, number(["KL 00 G", "2011"])),
  };
  const sheet = {
    size: [1024, 1024],
    pictures: new Map([
      [all.dial.map, [8, 8, 496, 496]],
      [all.plate.map, [520, 8, 496, 240]],
      [all.back.map, [520, 264, 496, 240]],
    ]),
  };
  return { all, sheet };
}

/** What page.html asks for. */
export async function build() {
  await fonts();
  const { all, sheet } = pictures();
  const place = (x, y, z) => new THREE.Matrix4().makeTranslation(x, y, z);
  const scene = new THREE.Group();
  const body = new THREE.Group();
  body.add(frame(), engine());
  put(body, new THREE.PlaneGeometry(0.196, 0.096).rotateY(Math.PI), all.back, 0, 0.585, -1.062).rotation.x = 0.3;
  const front = steering(all);
  const lower = legs();
  const wheels = [FRONT, REAR].map((z, i) => {
    const w = wheel(i === 1);
    w.position.set(0, RADIUS, z);
    return w;
  });
  const starter = kick();
  const leaning = stand();
  scene.add(body, front, lower, ...wheels, starter, leaning);
  const turn = new THREE.Matrix4().makeRotationX(-RAKE).setPosition(HEAD);
  return {
    name: "SM_Vehicle_Motorcycle_A",
    slot: slotOf,
    sheet,
    parts: [
      { name: "Body", source: body, origin: place(0, 0, 0) },
      { name: "Steering", source: front, origin: turn },
      { name: "Legs", source: lower, origin: turn },
      { name: "Wheel", source: wheels[0], origin: place(0, RADIUS, FRONT) },
      { name: "WheelRear", source: wheels[1], origin: place(0, RADIUS, REAR) },
      { name: "Kick", source: starter, origin: place(...KICK) },
      { name: "Stand", source: leaning, origin: place(...STAND) },
    ],
    points: {
      wheelRadius: RADIUS,
      halfBase: FRONT,
      seat: [0, 0.816, -0.38],
      pillion: [0, 0.896, -0.72],
      gripLeft: [-0.35, 1.094, 0.223],
      restLeft: [-0.175, 0.302, -0.035],
      rake: THREE.MathUtils.radToDeg(RAKE),
    },
    clips: (root) => [bake(root, "Roll", 2, { Wheel: (t) => [Math.PI * t, 0, 0], WheelRear: (t) => [Math.PI * t, 0, 0] })],
  };
}
