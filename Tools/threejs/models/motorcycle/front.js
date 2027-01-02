// What turns with the handlebar: fork, lamp in its housing, dial, bar with grips, levers and mirrors; and, sliding in it, the legs with the mudguard.
import * as THREE from "three";
import { blinkers } from "./fittings.js";
import {
  box,
  chrome,
  chromeSheet,
  dark,
  FRONT,
  lens,
  metal,
  mirror,
  paint,
  paintSheet,
  pipe,
  put,
  RADIUS,
  RAKE,
  rod,
  rubber,
  sphere,
  turned,
} from "./shared.js";
import { CLEAR, guard } from "./wheels.js";

// A place on the legs of the fork: x aside, `up` metres from the axle along the leg.
const leg = (x, up, ahead = 0) => [
  x,
  RADIUS + up * Math.cos(RAKE) + ahead * Math.sin(RAKE),
  FRONT - 0.012 - up * Math.sin(RAKE) + ahead * Math.cos(RAKE),
];

function housing(g) {
  const y = 0.918;
  const z = 0.47;
  const house = put(
    g,
    turned(
      [
        [0, -0.175],
        [0.05, -0.165],
        [0.082, -0.12],
        [0.094, -0.06],
        [0.097, 0],
        [0.097, 0.01],
      ],
      40,
      "z",
    ),
    paint,
    0,
    y,
    z,
  );
  house.scale.y = 1.02;
  put(
    g,
    turned(
      [
        [0.09, 0.03],
        [0.098, 0.03],
        [0.104, 0.02],
        [0.104, 0.006],
        [0.098, 0],
      ].reverse(),
      48,
      "z",
    ),
    chrome,
    0,
    y,
    z,
  );
  const glass = put(
    g,
    new THREE.SphereGeometry(0.2, 32, 10, 0, 2 * Math.PI, 0, 0.47).rotateX(Math.PI / 2),
    lens,
    0,
    y,
    z + 0.026 - 0.2 + 0.021,
  );
  glass.name = "lamp";
  const peak = new THREE.CylinderGeometry(0.108, 0.104, 0.075, 32, 1, true, -1.15, 2.3).rotateX(Math.PI / 2);
  put(g, peak, chromeSheet, 0, y, z + 0.052).rotation.z = Math.PI;
  for (const s of [-1, 1]) {
    put(
      g,
      turned(
        [
          [0.0, -0.03],
          [0.012, -0.026],
          [0.019, -0.008],
          [0.02, 0.004],
        ],
        18,
        "z",
      ),
      chrome,
      s * 0.072,
      y + 0.088,
      z - 0.035,
    );
    put(g, sphere(0.0175, 16, 10), lens, s * 0.072, y + 0.088, z - 0.032);
  }
  return { y, z };
}

function dial(g, face, y, z) {
  const d = new THREE.Group();
  put(
    d,
    turned(
      [
        [0.0, -0.05],
        [0.04, -0.045],
        [0.046, 0],
        [0.05, 0.002],
        [0.05, 0.01],
        [0.044, 0.012],
      ],
      36,
      "y",
    ),
    chrome,
  );
  const round = new THREE.CircleGeometry(0.0445, 40).rotateX(-Math.PI / 2);
  put(d, round, face, 0, 0.0085, 0).rotation.y = Math.PI;
  d.position.set(0, y + 0.094, z - 0.1);
  d.rotation.x = -0.36;
  g.add(d);
}

function bar(g) {
  const half = [
    [0.03, 1.018, 0.3],
    [0.1, 1.022, 0.302],
    [0.185, 1.075, 0.305],
    [0.25, 1.1, 0.285],
    [0.33, 1.098, 0.235],
    [0.405, 1.09, 0.19],
  ];
  const whole = [...half.map(([x, y, z]) => [-x, y, z]).reverse(), ...half];
  pipe(g, whole, 0.011, chrome, 110, 14);
  for (const s of [-1, 1]) {
    const on = (x) => [s * x, 1.0985 - Math.max(0, x - 0.3) * 0.085, 0.2535 - (x - 0.3) * 0.6];
    rod(g, on(0.288), on(0.407), 0.0165, rubber, 20);
    for (let i = 0; i < 7; i++) rod(g, on(0.298 + i * 0.016), on(0.302 + i * 0.016), 0.0178, rubber, 20);
    rod(g, on(0.248), on(0.282), 0.018, dark, 18);
    put(g, box(0.034, 0.034, 0.032, 0.007), dark, s * 0.262, 1.102, 0.288);
    pipe(
      g,
      [
        [s * 0.25, 1.1, 0.305],
        [s * 0.3, 1.1, 0.302],
        [s * 0.37, 1.086, 0.268],
        [s * 0.425, 1.08, 0.232],
      ],
      0.0055,
      metal,
      28,
      8,
    );
    put(g, sphere(0.0078, 10, 8), metal, s * 0.425, 1.08, 0.232);
    pipe(
      g,
      [
        [s * 0.25, 1.11, 0.282],
        [s * 0.262, 1.17, 0.29],
        [s * 0.3, 1.19, 0.282],
        [s * 0.305, 1.24, 0.272],
      ],
      0.0052,
      dark,
      28,
      8,
    );
    const back = put(g, sphere(0.056, 26, 14), dark, s * 0.305, 1.268, 0.276);
    back.scale.set(1, 0.92, 0.28);
    put(g, new THREE.CircleGeometry(0.05, 32).rotateY(Math.PI), mirror, s * 0.305, 1.268, 0.2596).scale.set(1, 0.92, 1);
    put(
      g,
      turned(
        [
          [0.051, -0.003],
          [0.055, 0],
          [0.051, 0.003],
        ],
        32,
        "z",
      ),
      dark,
      s * 0.305,
      1.268,
      0.262,
    ).scale.set(1, 0.92, 1);
    pipe(
      g,
      [
        [s * 0.24, 1.09, 0.31],
        [s * 0.16, 1.02, 0.4],
        [s * 0.1, 0.93, 0.39],
        [s * 0.05, 0.8, 0.36],
      ],
      0.004,
      rubber,
      30,
      6,
    );
  }
}

/** Fork, lamp and bar. `pictures`: the materials with a drawn face. */
export function steering(pictures) {
  const g = new THREE.Group();
  for (const s of [-1, 1]) {
    rod(g, leg(s * 0.088, 0.325), leg(s * 0.088, 0.7), 0.0275, paint, 24);
    rod(g, leg(s * 0.088, 0.2), leg(s * 0.088, 0.33), 0.0175, chrome, 18);
    put(
      g,
      turned(
        [
          [0.018, 0],
          [0.029, 0.004],
          [0.029, 0.02],
          [0.024, 0.026],
        ],
        22,
        "y",
      ),
      dark,
      ...leg(s * 0.088, 0.318),
    ).rotation.x = -RAKE;
  }
  for (const up of [0.47, 0.675]) {
    const a = put(g, box(0.215, 0.026, 0.07, 0.01), paint, ...leg(0, up, -0.03));
    a.rotation.x = -RAKE;
  }
  const { y, z } = housing(g);
  dial(g, pictures.dial, y, z);
  bar(g);
  blinkers(g, 0.84, 0.462, 1);
  const board = put(g, box(0.2, 0.1, 0.004, 0.002), dark, 0, 0.772, 0.515);
  const face = put(g, new THREE.PlaneGeometry(0.196, 0.096), pictures.plate, 0, 0.772, 0.5176);
  for (const o of [board, face]) o.rotation.x = -0.18;
  return g;
}

/** The lower legs and the mudguard: they move up and down with the wheel. */
export function legs() {
  const g = new THREE.Group();
  for (const s of [-1, 1]) {
    rod(g, leg(s * 0.088, 0.005), leg(s * 0.088, 0.262), 0.0255, metal, 22);
    put(
      g,
      turned(
        [
          [0.0255, 0],
          [0.028, 0.003],
          [0.028, 0.012],
          [0.02, 0.016],
        ],
        22,
        "y",
      ),
      rubber,
      ...leg(s * 0.088, 0.258),
    ).rotation.x = -RAKE;
    put(g, sphere(0.0255, 18, 10), metal, ...leg(s * 0.088, 0.005));
    put(g, box(0.022, 0.05, 0.05, 0.01), metal, s * 0.088, RADIUS, FRONT);
    for (const [a, r] of [
      [72, CLEAR - 0.005],
      [150, CLEAR - 0.005],
    ]) {
      const w = THREE.MathUtils.degToRad(a);
      rod(
        g,
        [s * 0.098, RADIUS + 0.01, FRONT],
        [s * 0.064, RADIUS + (r - 0.035) * Math.sin(w), FRONT + (r - 0.035) * Math.cos(w)],
        0.0058,
        paint,
        8,
      );
    }
  }
  rod(g, [-0.108, RADIUS, FRONT], [0.108, RADIUS, FRONT], 0.0095, chrome, 12);
  put(g, guard(CLEAR, 36, 184, 0.062, 0.058), paintSheet, 0, RADIUS, FRONT);
  return g;
}
