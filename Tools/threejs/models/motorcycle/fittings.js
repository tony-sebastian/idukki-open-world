// What is fastened to the frame: springs, rear end, blinkers, rests for the feet, chain, the guard for a saree and the bar before the engine, the stand.
import * as THREE from "three";
import { amber, at, box, chrome, dark, paint, paintSheet, pipe, plate, put, REAR, red, rod, rubber, turned } from "./shared.js";
import { CLEAR, guard } from "./wheels.js";

export function springs(g) {
  for (const s of [-1, 1]) {
    const a = at(s * 0.122, 0.712, -0.575);
    const b = at(s * 0.116, 0.345, -0.672);
    const on = (t) => a.clone().lerp(b, t).toArray();
    rod(g, on(0), on(0.42), 0.0255, paint, 20);
    rod(g, on(0.36), on(0.96), 0.009, chrome, 12);
    rod(g, on(0.84), on(0.94), 0.022, dark, 18);
    for (const t of [0, 1])
      put(
        g,
        turned(
          [
            [0.008, -0.016],
            [0.019, -0.014],
            [0.019, 0.014],
            [0.008, 0.016],
          ],
          16,
        ),
        dark,
        ...on(t),
      );
    const way = b.clone().sub(a).normalize();
    const u = at(1, 0, 0);
    const v = way.clone().cross(u).normalize();
    const coil = [];
    for (let i = 0; i <= 7 * 12; i++) {
      const c = a.clone().lerp(b, 0.42 + (0.44 * i) / 84);
      const w = (i / 12) * 2 * Math.PI;
      coil.push(
        c
          .addScaledVector(u, 0.0215 * Math.cos(w))
          .addScaledVector(v, 0.0215 * Math.sin(w))
          .toArray(),
      );
    }
    pipe(g, coil, 0.0042, chrome, 112, 6);
  }
}

export function tail(g) {
  const mud = guard(CLEAR + 0.026, 22, 188, 0.076, 0.052, 0.012);
  put(g, mud, paintSheet, 0, 0.405, REAR); // higher than the wheel: the springs give
  put(g, box(0.062, 0.05, 0.1, 0.016, 3), paint, 0, 0.716, -0.972);
  const lamp = put(g, new THREE.SphereGeometry(0.041, 24, 12, 0, 2 * Math.PI, 0, Math.PI / 2).rotateX(-Math.PI / 2), red, 0, 0.716, -1.022);
  lamp.scale.set(1, 0.92, 0.75);
  put(
    g,
    turned(
      [
        [0.041, 0],
        [0.045, 0.002],
        [0.045, 0.012],
        [0.041, 0.014],
      ],
      28,
      "z",
    ),
    chrome,
    0,
    0.716,
    -1.03,
  );
  blinkers(g, 0.685, -0.975, -1);
}

/** Two orange lamps on short arms. */
export function blinkers(g, y, z, way) {
  for (const s of [-1, 1]) {
    rod(g, [s * 0.03, y, z], [s * 0.125, y, z], 0.0062, chrome, 10);
    const house = put(
      g,
      turned(
        [
          [0.0, -0.036],
          [0.018, -0.031],
          [0.03, -0.012],
          [0.032, 0.004],
        ],
        22,
        "z",
      ),
      chrome,
      s * 0.145,
      y,
      z,
    );
    if (way < 0) house.rotation.y = Math.PI;
    const glass = put(
      g,
      new THREE.SphereGeometry(0.031, 20, 10, 0, 2 * Math.PI, 0, Math.PI / 2).rotateX((way * Math.PI) / 2),
      amber,
      s * 0.145,
      y,
      z + way * 0.004,
    );
    glass.scale.z = 0.45;
  }
}

export function rests(g) {
  rod(g, [-0.19, 0.285, -0.035], [0.19, 0.285, -0.035], 0.009, dark, 10);
  for (const s of [-1, 1]) {
    rod(g, [s * 0.125, 0.285, -0.035], [s * 0.225, 0.287, -0.035], 0.0165, rubber, 16);
    rod(g, [s * 0.095, 0.36, -0.52], [s * 0.19, 0.364, -0.525], 0.013, rubber, 14);
    rod(g, [s * 0.09, 0.4, -0.36], [s * 0.1, 0.355, -0.52], 0.008, dark, 8);
  }
  pipe(
    g,
    [
      [0.118, 0.31, -0.115],
      [0.13, 0.3, -0.05],
      [0.128, 0.292, 0.06],
      [0.132, 0.305, 0.1],
    ],
    0.0062,
    chrome,
    30,
    8,
  ); // gears, left
  rod(g, [0.128, 0.307, 0.1], [0.172, 0.309, 0.1], 0.0095, rubber, 12);
  pipe(
    g,
    [
      [-0.1, 0.27, -0.16],
      [-0.15, 0.25, -0.1],
      [-0.158, 0.262, 0.03],
      [-0.156, 0.285, 0.085],
    ],
    0.0068,
    chrome,
    30,
    8,
  ); // brake, right
  put(g, box(0.05, 0.01, 0.036, 0.004), rubber, -0.165, 0.292, 0.096);
  pipe(
    g,
    [
      [0.086, 0.2, -0.16],
      [0.1, 0.12, -0.27],
      [0.1, 0.1, -0.31],
    ],
    0.009,
    dark,
    16,
    8,
  ); // the other stand, folded up
  pipe(
    g,
    [
      [-0.086, 0.2, -0.16],
      [-0.1, 0.12, -0.27],
      [-0.1, 0.1, -0.31],
    ],
    0.009,
    dark,
    16,
    8,
  );
}

export function chain(g) {
  const x = 0.071;
  for (const [y0, y1] of [
    [0.415, 0.418],
    [0.327, 0.234],
  ])
    rod(g, [x, y0, -0.15], [x, y1, REAR], 0.0055, dark, 6);
  const cover = [
    [-0.3, 0.435],
    [-0.6, 0.445],
    [-0.74, 0.43],
    [-0.8, 0.39],
    [-0.79, 0.37],
    [-0.72, 0.405],
    [-0.6, 0.418],
    [-0.3, 0.41],
  ];
  put(g, plate(cover, 0.062, 0.084, 0.004, 2), paint);
}

// The bar before the engine on both sides, and on the left the rest and the rods that keep a saree out of the wheel.
export function guards(g) {
  for (const s of [-1, 1]) {
    pipe(
      g,
      [
        [s * 0.018, 0.635, 0.3],
        [s * 0.12, 0.64, 0.292],
        [s * 0.205, 0.62, 0.285],
        [s * 0.222, 0.56, 0.28],
        [s * 0.222, 0.38, 0.262],
        [s * 0.205, 0.318, 0.255],
        [s * 0.12, 0.3, 0.235],
        [s * 0.05, 0.3, 0.17],
      ],
      0.0115,
      chrome,
      64,
      12,
    );
    pipe(
      g,
      [
        [s * 0.022, 0.48, 0.24],
        [s * 0.12, 0.47, 0.272],
        [s * 0.221, 0.47, 0.272],
      ],
      0.0095,
      chrome,
      30,
      10,
    );
  }
  const x = 0.178;
  pipe(
    g,
    [
      [0.1, 0.742, -0.56],
      [x, 0.735, -0.6],
      [x + 0.006, 0.728, -0.86],
      [x - 0.004, 0.68, -0.95],
      [0.1, 0.655, -0.975],
    ],
    0.0065,
    dark,
    48,
    8,
  );
  pipe(
    g,
    [
      [x, 0.735, -0.6],
      [x + 0.016, 0.52, -0.57],
      [x + 0.022, 0.325, -0.55],
      [x + 0.022, 0.305, -0.6],
      [x + 0.022, 0.305, -0.78],
      [x + 0.02, 0.335, -0.81],
      [x + 0.006, 0.728, -0.86],
    ],
    0.0065,
    dark,
    80,
    8,
  );
  put(g, box(0.075, 0.008, 0.2, 0.003), dark, x - 0.01, 0.31, -0.69);
  for (let i = 0; i < 5; i++)
    rod(g, [x + 0.004, 0.725 - i * 0.012, -0.655 - i * 0.052], [x + 0.02, 0.5 - i * 0.036, -0.572 - i * 0.008], 0.0038, dark, 6);
  rod(g, [0.1, 0.34, -0.66], [x, 0.31, -0.66], 0.007, dark, 8);
}

/** The stand on the left side, as it is when the machine leans on it. Its hinge: STAND. */
export const STAND = [0.07, 0.262, -0.055];
export function stand() {
  const g = new THREE.Group();
  const [x, y, z] = STAND;
  put(
    g,
    turned(
      [
        [0.008, -0.012],
        [0.015, -0.012],
        [0.015, 0.012],
        [0.008, 0.012],
      ],
      16,
      "z",
    ),
    dark,
    x,
    y,
    z,
  );
  pipe(
    g,
    [
      [x, y, z],
      [x + 0.04, y - 0.1, z - 0.004],
      [x + 0.105, 0.012, z - 0.012],
    ],
    0.0088,
    dark,
    24,
    10,
  );
  put(g, box(0.05, 0.008, 0.05, 0.003), dark, x + 0.112, 0.006, z - 0.012).rotation.z = -0.12;
  return g;
}
