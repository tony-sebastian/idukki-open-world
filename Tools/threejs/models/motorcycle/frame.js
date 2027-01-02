// Frame, tank, saddle and boxes of the motorcycle.
import * as THREE from "three";
import { chain, guards, rests, springs, tail } from "./fittings.js";
import { along, at, box, chrome, dark, gold, leather, paint, pipe, plate, put, REAR, rod, sphere, swollen, turned } from "./shared.js";

function tubes(g) {
  rod(g, [0, 0.985, 0.287], [0, 0.79, 0.386], 0.03, paint, 24); // the head, on the axis the front turns round
  pipe(
    g,
    [
      [0, 0.9, 0.31],
      [0, 0.875, 0.2],
      [0, 0.82, -0.05],
      [0, 0.78, -0.2],
    ],
    0.019,
    paint,
  );
  pipe(
    g,
    [
      [0, 0.82, 0.345],
      [0, 0.66, 0.3],
      [0, 0.46, 0.215],
      [0, 0.37, 0.19],
    ],
    0.017,
    paint,
  );
  pipe(
    g,
    [
      [0, 0.79, -0.18],
      [0, 0.6, -0.225],
      [0, 0.34, -0.25],
    ],
    0.017,
    paint,
  );
  for (const s of [-1, 1]) {
    pipe(
      g,
      [
        [s * 0.03, 0.785, -0.17],
        [s * 0.088, 0.765, -0.3],
        [s * 0.1, 0.748, -0.6],
        [s * 0.09, 0.775, -0.84],
      ],
      0.0115,
      paint,
    );
    pipe(
      g,
      [
        [s * 0.03, 0.4, -0.245],
        [s * 0.088, 0.5, -0.36],
        [s * 0.1, 0.735, -0.6],
      ],
      0.0105,
      paint,
    );
    pipe(
      g,
      [
        [s * 0.05, 0.37, -0.235],
        [s * 0.088, 0.35, -0.4],
        [s * 0.092, 0.325, REAR],
      ],
      0.0145,
      dark,
    ); // the arm of the rear wheel
    put(g, box(0.008, 0.06, 0.07, 0.003), dark, s * 0.095, 0.325, REAR - 0.01);
    put(
      g,
      plate(
        [
          [0.24, 0.33],
          [0.24, 0.41],
          [0.15, 0.43],
          [0.14, 0.33],
        ],
        s > 0 ? 0.03 : -0.038,
        s > 0 ? 0.038 : -0.03,
        0.001,
        1,
      ),
      dark,
    );
  }
  rod(g, [-0.1, 0.325, REAR], [0.1, 0.325, REAR], 0.009, chrome, 12);
  pipe(
    g,
    [
      [0.05, 0.36, 0.19],
      [0.05, 0.27, 0.08],
      [0.05, 0.26, -0.12],
      [0.05, 0.33, -0.25],
    ],
    0.011,
    paint,
  );
  pipe(
    g,
    [
      [-0.05, 0.36, 0.19],
      [-0.05, 0.27, 0.08],
      [-0.05, 0.26, -0.12],
      [-0.05, 0.33, -0.25],
    ],
    0.011,
    paint,
  );
}

const U = [0, 0.07, 0.2, 0.4, 0.65, 0.87, 1];
const tankShape = {
  z0: 0.272,
  z1: -0.2,
  wide: along([0.055, 0.098, 0.126, 0.138, 0.126, 0.092, 0.06], U),
  top: along([0.925, 0.962, 0.985, 0.99, 0.968, 0.925, 0.89], U),
  bottom: along([0.845, 0.806, 0.78, 0.772, 0.776, 0.784, 0.8], U),
  square: 2.45,
};
function tank(g) {
  const body = swollen(tankShape);
  put(g, body.geometry, paint);
  put(
    g,
    turned(
      [
        [0.0, 0.026],
        [0.02, 0.0255],
        [0.029, 0.021],
        [0.031, 0.006],
        [0.036, 0],
        [0.036, -0.012],
      ].reverse(),
      28,
      "y",
    ),
    chrome,
    0,
    0.99,
    0.075,
  );
  for (const s of [-1, 1])
    for (const [grow, r] of [
      [0, 0.0022],
      [-0.0075, 0.0009],
    ]) {
      const line = [];
      for (let i = 0; i < 64; i++) {
        const a = (i / 64) * 2 * Math.PI;
        const pow = (v, k) => Math.sign(v) * Math.abs(v) ** k;
        const z = 0.045 + (0.165 + grow) * pow(Math.cos(a), 0.62);
        const y = 0.872 + 0.035 * ((z - 0.045) / 0.165) * 0.25 + (0.046 + grow) * pow(Math.sin(a), 0.72);
        line.push([s * (body.side(z, y) + 0.0004), y, z]);
      }
      pipe(g, line, r, gold, 96, 4, true);
    }
}

function saddle(g) {
  const V = [0, 0.05, 0.16, 0.3, 0.44, 0.56, 0.68, 0.86, 0.96, 1];
  const shape = {
    z0: -0.168,
    z1: -0.93,
    wide: along([0.05, 0.088, 0.116, 0.136, 0.143, 0.136, 0.132, 0.125, 0.11, 0.075], V),
    top: along([0.862, 0.868, 0.846, 0.816, 0.82, 0.862, 0.893, 0.9, 0.893, 0.872], V),
    bottom: along([0.79, 0.776, 0.754, 0.74, 0.742, 0.766, 0.788, 0.796, 0.804, 0.82], V),
    square: 3.1,
    rows: 150,
    round: 30,
    sunk: (z) => (z < -0.2 && z > -0.9 ? 0.0055 * Math.exp(-(((((z + 9) % 0.046) - 0.023) / 0.0065) ** 2)) : 0), // seams across it
  };
  const body = swollen(shape);
  put(g, body.geometry, leather);
  const low = (z) => shape.bottom((z - shape.z0) / (shape.z1 - shape.z0));
  for (const s of [-1, 1]) {
    const edge = [];
    for (let i = 0; i <= 24; i++) {
      const z = -0.2 - (i / 24) * 0.7;
      const y = low(z) + 0.016;
      edge.push([s * (body.side(z, y) + 0.0008), y, z]);
    }
    pipe(g, edge, 0.0032, leather, 60, 6);
  }
  pipe(
    g,
    [
      [0.118, 0.8, -0.8],
      [0.128, 0.85, -0.9],
      [0.115, 0.965, -0.955],
      [0.06, 0.992, -0.97],
      [-0.06, 0.992, -0.97],
      [-0.115, 0.965, -0.955],
      [-0.128, 0.85, -0.9],
      [-0.118, 0.8, -0.8],
    ],
    0.0085,
    dark,
    64,
    10,
  );
}

function boxes(g) {
  put(g, box(0.17, 0.155, 0.128, 0.012, 3), dark, 0, 0.625, -0.232); // battery on one side, air on the other
  for (const s of [-1, 1]) {
    put(g, box(0.006, 0.128, 0.104, 0.003), chrome, s * 0.088, 0.625, -0.232);
    put(g, sphere(0.007, 10, 8), chrome, s * 0.09, 0.553, -0.232);
    const o = [
      [-0.325, 0.6],
      [-0.5, 0.592],
      [-0.552, 0.57],
      [-0.565, 0.545],
      [-0.43, 0.437],
      [-0.385, 0.428],
      [-0.345, 0.452],
      [-0.325, 0.5],
    ];
    const soft = new THREE.CatmullRomCurve3(
      o.map(([z, y]) => at(0, y, z)),
      true,
      "centripetal",
    )
      .getPoints(72)
      .slice(0, -1);
    const grown = (k) => soft.map((p) => [-0.44 + (p.z + 0.44) * k, 0.53 + (p.y - 0.53) * k]);
    put(g, plate(grown(1), s > 0 ? 0.078 : -0.132, s > 0 ? 0.132 : -0.078, 0.014, 5), paint);
    pipe(
      g,
      grown(0.83).map(([z, y]) => [s * 0.1322, y, z]),
      0.0013,
      gold,
      64,
      4,
      true,
    );
    put(g, sphere(0.008, 12, 8), chrome, s * 0.131, 0.578, -0.36);
  }
}

/** Everything that does not move. */
export function frame() {
  const g = new THREE.Group();
  for (const build of [tubes, tank, saddle, boxes, springs, tail, rests, chain, guards]) build(g);
  return g;
}
