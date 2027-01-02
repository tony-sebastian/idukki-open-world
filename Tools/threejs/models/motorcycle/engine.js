// The single upright cylinder with its fins, the case under it with a cover on each side, the carburettor and the long silencer.
import * as THREE from "three";
import { box, chrome, dark, metal, pipe, plate, put, rod, round, rubber, sphere, turned } from "./shared.js";

const C = 0.045; // the cylinder stands here along z

function cylinder(g) {
  put(
    g,
    turned(
      [
        [0.078, 0.445],
        [0.078, 0.462],
        [0.066, 0.466],
        [0.066, 0.492],
        [0.05, 0.492],
      ],
      32,
      "y",
    ),
    metal,
    0,
    0,
    C,
  );
  put(g, new THREE.CylinderGeometry(0.054, 0.054, 0.13, 24), dark, 0, 0.55, C);
  for (let i = 0; i < 10; i++) put(g, box(0.176, 0.0042, 0.196, 0.002, 1), dark, 0, 0.497 + i * 0.0108, C); // iron, black
  put(g, box(0.13, 0.1, 0.14, 0.02), metal, 0, 0.65, C);
  for (let i = 0; i < 7; i++) {
    const less = i > 4 ? (i - 4) * 0.012 : 0;
    put(g, box(0.19 - less, 0.0046, 0.216 - less, 0.002, 1), metal, 0, 0.609 + i * 0.0128, C);
  }
  for (const z of [-0.036, 0.036]) {
    put(g, box(0.116, 0.038, 0.058, 0.014, 3), metal, 0, 0.718, C + z); // the two covers over the valves
    for (const x of [-0.045, 0.045])
      put(
        g,
        turned(
          [
            [0, 0.743],
            [0.0065, 0.742],
            [0.0065, 0.734],
          ],
          10,
          "y",
        ),
        chrome,
        x,
        0,
        C + z,
      );
  }
  for (const x of [-0.052, 0.052]) {
    const plug = rod(g, [x, 0.668, C + 0.02], [x * 2.15, 0.7, C + 0.035], 0.0075, rubber);
    plug.name = "plug";
    pipe(
      g,
      [
        [x * 2.1, 0.699, C + 0.035],
        [x * 2.2, 0.75, C - 0.01],
        [x, 0.775, C - 0.09],
      ],
      0.0035,
      rubber,
      16,
      6,
    );
  }
}

// The case: a body in the middle and, on each side, a polished cover round the crank in front and the clutch or the gears behind.
function caseOfIt(g) {
  const mid = round([
    [0.06, 0.372, 0.093],
    [-0.1, 0.375, 0.098],
    [-0.02, 0.3, 0.04],
  ]);
  put(g, plate(mid, -0.066, 0.066, 0.006), metal);
  const left = round([
    [0.072, 0.356, 0.07],
    [-0.088, 0.374, 0.098],
  ]);
  put(g, plate(left, 0.064, 0.108, 0.014, 5), metal);
  put(
    g,
    plate(
      round(
        [
          [0.072, 0.356, 0.07],
          [-0.088, 0.374, 0.098],
        ],
        -0.022,
      ),
      0.1,
      0.1155,
      0.007,
      4,
    ),
    metal,
  );
  put(
    g,
    turned(
      [
        [0, 0.126],
        [0.028, 0.1255],
        [0.034, 0.121],
        [0.034, 0.112],
      ],
      32,
    ),
    metal,
    0,
    0.378,
    -0.092,
  );
  const right = round([
    [0.058, 0.38, 0.082],
    [-0.1, 0.37, 0.08],
    [0.04, 0.43, 0.05],
  ]);
  put(g, plate(right, -0.1, -0.064, 0.012, 5), metal);
  put(
    g,
    turned(
      [
        [0.05, -0.096],
        [0.046, -0.112],
        [0.03, -0.119],
        [0, -0.12],
      ].reverse(),
      32,
    ),
    metal,
    0,
    0.385,
    0.05,
  );
  put(
    g,
    turned(
      [
        [0.042, -0.096],
        [0.038, -0.108],
        [0, -0.111],
      ].reverse(),
      32,
    ),
    metal,
    0,
    0.37,
    -0.105,
  );
  for (const [outline, x] of [
    [
      round(
        [
          [0.072, 0.356, 0.07],
          [-0.088, 0.374, 0.098],
        ],
        -0.011,
      ),
      0.1075,
    ],
    [
      round(
        [
          [0.058, 0.38, 0.082],
          [-0.1, 0.37, 0.08],
        ],
        -0.01,
      ),
      -0.1,
    ],
  ])
    for (let i = 0; i < 11; i++) {
      const [z, y] = outline[Math.floor((i / 11) * outline.length)];
      put(g, new THREE.CylinderGeometry(0.0042, 0.0042, 0.004, 6).rotateZ(Math.PI / 2), chrome, x, y, z);
    }
}

function breathing(g) {
  rod(g, [-0.01, 0.645, C - 0.085], [-0.015, 0.64, -0.095], 0.021, metal, 18);
  put(
    g,
    turned(
      [
        [0.019, -0.04],
        [0.027, -0.032],
        [0.027, 0.022],
        [0.021, 0.03],
        [0.012, 0.05],
        [0, 0.051],
      ],
      20,
      "y",
    ),
    metal,
    -0.015,
    0.64,
    -0.108,
  );
  put(
    g,
    turned(
      [
        [0.024, -0.032],
        [0.024, -0.056],
        [0.01, -0.06],
        [0, -0.06],
      ].reverse(),
      20,
      "y",
    ),
    metal,
    -0.015,
    0.64,
    -0.108,
  );
  rod(g, [-0.015, 0.64, -0.125], [-0.02, 0.63, -0.19], 0.026, rubber, 18);
  pipe(
    g,
    [
      [0.02, 0.77, -0.05],
      [0.03, 0.72, -0.1],
      [0.005, 0.655, -0.115],
    ],
    0.0045,
    rubber,
    20,
    6,
  ); // petrol
}

function exhaust(g) {
  put(
    g,
    turned(
      [
        [0.03, 0],
        [0.034, 0.004],
        [0.034, 0.014],
        [0.027, 0.02],
      ],
      24,
      "z",
    ),
    chrome,
    -0.032,
    0.648,
    C + 0.088,
  );
  pipe(
    g,
    [
      [-0.032, 0.648, C + 0.09],
      [-0.05, 0.64, 0.192],
      [-0.078, 0.585, 0.232],
      [-0.096, 0.47, 0.238],
      [-0.106, 0.34, 0.206],
      [-0.116, 0.262, 0.11],
      [-0.126, 0.25, -0.03],
      [-0.136, 0.256, -0.2],
    ],
    0.0195,
    chrome,
    72,
    16,
  );
  const silencer = put(
    g,
    turned(
      [
        [0.0205, 0],
        [0.026, 0.012],
        [0.041, 0.1],
        [0.0445, 0.16],
        [0.0445, 0.6],
        [0.041, 0.66],
        [0.028, 0.76],
        [0.022, 0.79],
        [0.0185, 0.79],
        [0.0185, 0.74],
      ],
      32,
      "z",
    ),
    chrome,
    -0.138,
    0.256,
    -0.19,
  );
  silencer.rotation.set(0.075, Math.PI + 0.035, 0);
  rod(g, [-0.1, 0.4, -0.52], [-0.14, 0.3, -0.56], 0.007, dark, 8);
}

/** Everything that does not move of the engine. */
export function engine() {
  const g = new THREE.Group();
  cylinder(g);
  caseOfIt(g);
  breathing(g);
  exhaust(g);
  return g;
}

/** The pedal that starts it, on the right, round its own shaft (x = -0.105, y = 0.405, z = -0.155). */
export function kick() {
  const g = new THREE.Group();
  const [x, y, z] = KICK;
  put(
    g,
    turned(
      [
        [0.017, -0.012],
        [0.02, 0],
        [0.017, 0.012],
      ],
      18,
    ),
    metal,
    x - 0.014,
    y,
    z,
  );
  pipe(
    g,
    [
      [x - 0.016, y, z],
      [x - 0.024, y + 0.07, z - 0.018],
      [x - 0.034, y + 0.15, z - 0.02],
      [x - 0.03, y + 0.205, z + 0.005],
    ],
    0.0085,
    chrome,
    24,
    10,
  );
  rod(g, [x - 0.03, y + 0.205, z + 0.005], [x - 0.115, y + 0.207, z + 0.005], 0.0125, rubber, 14);
  put(g, sphere(0.0125, 12, 8), rubber, x - 0.115, y + 0.207, z + 0.005);
  return g;
}
export const KICK = [-0.105, 0.405, -0.155];
