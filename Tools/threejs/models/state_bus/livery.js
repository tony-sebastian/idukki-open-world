// What is painted on the state buses: sides, front, back and the frame of the windscreen, each drawn on a canvas.
import { cv, L, W, Y0, YB, YP, YS } from "./measures.js";
// ---- liveries
export const K = {
  minnal: {
    body: "#f4f3ef",
    low: "#c4161c",
    line: "#e08a1a",
    pil: 0x14171a,
    name: "Super Air Deluxe",
    rim: 0x55585c,
    seat: 0x27449a,
    no: "ATC 157",
    plate: "KL-15 A 1987",
  },
  plain: { body: "#f4f3ef", low: "#c4161c", line: "#f4f3ef", pil: 0x14171a, rim: 0x55585c, seat: 0x27449a },
  blue: { body: "#1c57b4", low: "#123a80", line: "#1c57b4", pil: 0x14171a, rim: 0x55585c, seat: 0x27449a },
  jet: {
    body: "#b9bfc6",
    low: "#a2a9b1",
    line: "#b9bfc6",
    pil: 0x14171a,
    name: "Silver Line Jet",
    rim: 0x6a6e72,
    seat: 0x27449a,
    no: "RPC 148",
    plate: "KL-15 A 812",
  },
  fast: {
    body: "#f2d63c",
    low: "#c11f22",
    line: "#c11f22",
    pil: 0xe9cf3e,
    name: "SUPER FAST",
    rim: 0xd9b92c,
    seat: 0x7a2a22,
    no: "RPK 604",
    plate: "KL-15 A 1342",
  },
};
export const poly = (x, P, f, s, w) => {
  x.beginPath();
  P.forEach((p, i) => {
    if (i) x.lineTo(...p);
    else x.moveTo(...p);
  });
  x.closePath();
  if (f) {
    x.fillStyle = f;
    x.fill();
  }
  if (s) {
    x.strokeStyle = s;
    x.lineWidth = w;
    x.lineJoin = "round";
    x.stroke();
  }
};
// Names and badges of real companies are drawn only when the owner has said so (options.realNames).
export let realNames = false;
export let route = ["", "", ""];
export const MAKER = /ASHOK/; // the maker of the chassis is a private company: only with options.maker
export let maker = false;
export const REAL = /KSRTC|K S R T C|KERALA STATE|Kerala State|മിന്നൽ|Super Air Deluxe|SILVER LINE JET|Silver Line Jet|KL-15|ATC|RPK|RPC/;
export const txt = (x, s, X, Y, h, f, col, al = "center", wd) => {
  if (!s || (!realNames && REAL.test(s)) || (!maker && MAKER.test(s))) return;
  x.save();
  x.translate(X, Y);
  const k = h / 100;
  x.scale(k, k);
  x.font = `100px ${f}`;
  x.textAlign = al;
  x.textBaseline = "middle";
  x.fillStyle = col;
  if (wd) {
    const w = x.measureText(s).width * k;
    x.scale(wd / w, 1);
  }
  x.fillText(s, 0, 0);
  if (f === "ML") {
    x.strokeStyle = col;
    x.lineWidth = 7;
    x.lineJoin = "round";
    x.strokeText(s, 0, 0);
  }
  x.restore();
};
export function bolt(x, X, Y, s, m) {
  const P = [
    [-0.86, -0.66],
    [-0.06, -0.24],
    [-0.16, -0.06],
    [0.46, 0.14],
    [0.32, 0.32],
    [0.98, 0.84],
    [0.02, 0.46],
    [0.12, 0.28],
    [-0.56, 0.1],
    [-0.4, -0.12],
  ];
  const Q = P.map(([a, b]) => [X + m * a * s, Y + b * s]);
  poly(x, Q, "#f3b21f", "#f3b21f", 0.1 * s);
  poly(x, Q, "#d3231c");
}
export function disc(x, X, Y, r, mode) {
  if (!realNames) return;
  x.beginPath();
  x.arc(X, Y, r, 0, 7);
  x.fillStyle = mode === "name" ? "#ee7a22" : "#f6f4ee";
  x.fill();
  x.strokeStyle = mode === "name" ? "#d3231c" : "#1f7a4a";
  x.lineWidth = r * (mode === "name" ? 0.08 : 0.22);
  x.stroke();
  if (mode === "name") txt(x, "മിന്നൽ", X, Y, r * 0.62, "ML", "#c4161c", "center", r * 1.75);
  else {
    x.strokeStyle = "#c4161c";
    x.lineWidth = r * 0.09;
    x.beginPath();
    x.arc(X, Y, r * 0.6, 0, 7);
    x.stroke();
    x.beginPath();
    for (let i = 0; i < 8; i++) {
      const a = (i * Math.PI) / 4;
      x.moveTo(X + r * 0.16 * Math.cos(a), Y + r * 0.16 * Math.sin(a));
      x.lineTo(X + r * 0.58 * Math.cos(a), Y + r * 0.58 * Math.sin(a));
    }
    x.lineWidth = r * 0.07;
    x.stroke();
    x.beginPath();
    x.arc(X, Y, r * 0.17, 0, 7);
    x.fillStyle = "#c4161c";
    x.fill();
  }
}
// side art: d = metres from the front, m = +1 when the front is on the picture's right (driver side)
export function sideTex(k, right) {
  const q = K[k],
    S = 360,
    H = YB - Y0;
  return cv(Math.round(L * S), Math.round(H * S), (x) => {
    x.scale(S, S);
    const X = (d) => (right ? L - d : d),
      m = right ? 1 : -1,
      Y = (y) => YB - y;
    const rect = (d0, d1, y0, y1, c) => {
      x.fillStyle = c;
      x.fillRect(Math.min(X(d0), X(d1)), Y(y1), Math.abs(d1 - d0), y1 - y0);
    };
    x.fillStyle = q.body;
    x.fillRect(0, 0, L, H);
    if (k === "fast") {
      rect(0, L, Y0, 0.98, q.low);
      rect(0, L, 1.6, 1.76, q.low);
      poly(
        x,
        [
          [X(2.3), Y(1.2)],
          [X(2.05), Y(1.29)],
          [X(2.3), Y(1.38)],
          [X(L), Y(1.38)],
          [X(L), Y(1.2)],
        ],
        q.low,
      );
      rect(0, L, 1.03, 1.06, "#f7efc8");
      disc(x, X(8.9), Y(1.49), 0.17, "e");
      txt(x, "KERALA STATE ROAD TRANSPORT CORPORATION", X(5.4), Y(1.49), 0.15, "SansB", "#a3181b");
    } else {
      rect(0, L, Y0, YS, q.low);
      rect(0, L, YS, YS + 0.012, "rgba(0,0,0,.25)");
    }
    if (k === "minnal") {
      rect(0, L, YB - 0.055, YB, q.line);
      for (const [d, len] of [
        [3.05, 2.75],
        [7.55, 2.7],
      ])
        for (let i = 0; i < 7; i++) {
          const y = 1.55 - i * 0.077,
            a = d + 0.25 - i * 0.13,
            b = d + len - i * 0.05;
          poly(
            x,
            [
              [X(a), Y(y)],
              [X(a - 0.03), Y(y - 0.036)],
              [X(b - 0.03 * i), Y(y - 0.036)],
              [X(b), Y(y)],
            ],
            "#2a55a5",
          );
        }
      bolt(x, X(3.0), Y(1.36), 0.62, m);
      disc(x, X(2.98), Y(1.34), 0.215, "e");
      bolt(x, X(7.5), Y(1.36), 0.7, m);
      disc(x, X(7.5), Y(1.36), 0.235, "name");
      txt(x, "Super Air Deluxe", X(6.05), Y(1.66), 0.155, "SerifB", "#22499a");
      txt(x, "Kerala State Road Transport Corporation", X(3.75), Y(1.755), 0.1, "SerifB", "#c4161c");
    }
    if (k === "jet") {
      rect(0, L, 0.8, 0.9, "#d8431f");
      for (const d of [1.9])
        for (const [o, c] of [
          [0, "#d8431f"],
          [0.34, "#f4f4f0"],
          [0.68, "#1f5a3c"],
        ])
          poly(
            x,
            [
              [X(d + o), Y(1.62)],
              [X(d + o + 0.26), Y(1.62)],
              [X(d + o + 0.8), Y(1.05)],
              [X(d + o + 0.66), Y(1.05)],
            ],
            c,
          );
      txt(x, "SILVER LINE JET", X(5.6), Y(1.6), 0.24, "SansB", "#1f56b0");
    }
    // panel joints, fuel flap, soft road dirt
    x.fillStyle = "rgba(30,30,34,.35)";
    for (const d of [2.55, 4.0, 5.4, 6.8, 8.2, 9.5]) x.fillRect(X(d) - 0.005, 0.06, 0.01, H);
    const g = x.createLinearGradient(0, H - 0.55, 0, H);
    g.addColorStop(0, "rgba(84,70,52,0)");
    g.addColorStop(1, "rgba(84,70,52,.38)");
    x.fillStyle = g;
    x.fillRect(0, H - 0.55, L, 0.55);
    if (right) {
      x.strokeStyle = "rgba(30,30,34,.55)";
      x.lineWidth = 0.012;
      x.strokeRect(X(5.05) - 0.25, Y(1.1), 0.5, 0.32);
    }
  });
}
export function frontTex(k) {
  const q = K[k],
    S = 760,
    H = 1.72 - Y0;
  return cv(Math.round(W * S), Math.round(H * S), (x) => {
    x.scale(S, S);
    const X = (a) => a + W / 2,
      Y = (y) => 1.72 - y;
    x.fillStyle = q.body;
    x.fillRect(0, 0, W, H);
    if (k === "fast") {
      x.fillStyle = q.low;
      x.fillRect(0, Y(1.7), W, 0.24);
      x.fillRect(0, Y(1.13), W, 1);
      x.fillStyle = "#f4f0e4";
      x.fillRect(0, Y(0.6), W, 0.045);
      txt(x, "SUPER FAST", X(0), Y(1.63), 0.105, "SansB", "#f6ecc8");
      txt(x, q.no, X(-0.88), Y(1.32), 0.17, "Anton", "#b8181b");
    } else {
      x.fillStyle = q.low;
      x.fillRect(0, Y(YS), W, 1);
      x.fillStyle = "rgba(0,0,0,.3)";
      x.fillRect(0, Y(YS), W, 0.012);
      if (q.name)
        txt(
          x,
          k === "jet" ? "SILVER LINE JET" : q.name,
          X(0),
          Y(1.61),
          k === "jet" ? 0.09 : 0.12,
          k === "jet" ? "SansB" : "SerifB",
          "#22499a",
        );
      if (q.no) txt(x, q.no, X(-0.86), Y(1.4), 0.17, "Anton", "#c4161c");
      if (k === "jet") {
        x.fillStyle = "#d8431f";
        x.fillRect(0, Y(0.9), W, 0.1);
        for (const m of [-1, 1])
          for (const [o, c] of [
            [0, "#d8431f"],
            [0.17, "#f4f4f0"],
            [0.34, "#1f5a3c"],
          ])
            poly(
              x,
              [
                [X(m * (0.64 + o)), Y(1.62)],
                [X(m * (0.78 + o)), Y(1.62)],
                [X(m * (0.6 + o * 0.55)), Y(1.38)],
              ],
              c,
            );
      }
      if (k === "minnal") {
        bolt(x, X(0.88), Y(1.41), 0.23, -1);
        disc(x, X(0.88), Y(1.41), 0.095, "name");
      }
    }
    // grille: trapezoid with dark slots
    const tw = (y) => 0.4 + (y - 0.86) * 0.2;
    poly(
      x,
      [
        [X(-tw(0.84) - 0.05), Y(0.835)],
        [X(tw(0.84) + 0.05), Y(0.835)],
        [X(tw(1.52) + 0.05), Y(1.535)],
        [X(-tw(1.52) - 0.05), Y(1.535)],
      ],
      null,
      "rgba(20,20,24,.55)",
      0.012,
    );
    x.fillStyle = "#101214";
    x.fillRect(X(-tw(1.44)), Y(1.475), 2 * tw(1.44), 0.075);
    txt(x, "ASHOK LEYLAND", X(0), Y(1.436), 0.062, "SansB", "#d8dadc", "center", 0.78);
    for (let i = 0; i < 7; i++) {
      const y = 1.345 - i * 0.075;
      poly(
        x,
        [
          [X(-tw(y)), Y(y + 0.022)],
          [X(tw(y)), Y(y + 0.022)],
          [X(tw(y - 0.03)), Y(y - 0.022)],
          [X(-tw(y - 0.03)), Y(y - 0.022)],
        ],
        "#0d0f11",
      );
    }
    if (q.plate && realNames) {
      x.fillStyle = "#f0b41c";
      x.fillRect(X(-0.27), Y(0.67), 0.54, 0.125);
      x.strokeStyle = "#181818";
      x.lineWidth = 0.008;
      x.strokeRect(X(-0.262), Y(0.663), 0.524, 0.111);
      txt(x, q.plate, X(0), Y(0.606), 0.088, "Anton", "#151515", "center", 0.47);
    }
    x.fillStyle = "rgba(8,8,10,.8)";
    for (const s of [-1, 1]) {
      x.fillRect(X(s * 0.62) - 0.055, Y(0.7), 0.11, 0.075);
    }
    const g = x.createLinearGradient(0, H - 0.4, 0, H);
    g.addColorStop(0, "rgba(84,70,52,0)");
    g.addColorStop(1, "rgba(84,70,52,.32)");
    x.fillStyle = g;
    x.fillRect(0, H - 0.4, W, 0.4);
  });
}
/** @param within the same sheet from the driver's seat: lettering stuck on glass is white from behind. */
export function screenTex(k, within = false) {
  const S = 620,
    H = 1.24;
  return cv(Math.round(W * S), Math.round(H * S), (x) => {
    x.scale(S, S);
    x.clearRect(0, 0, W, H);
    x.fillStyle = "#0c0e10";
    x.beginPath();
    x.rect(0, 0, W, H);
    x.roundRect(0.1, 0.07, W - 0.2, H - 0.13, 0.13);
    x.fill("evenodd");
    if (k === "blue" || k === "plain") return;
    if (k !== "jet") x.fillStyle = "#f3f4f2";
    if (k !== "jet" && realNames) {
      x.beginPath();
      x.roundRect(0.13, 0.1, 1.06, k === "minnal" ? 0.31 : 0.25, [0.1, 0, 0, 0]);
      x.fill();
    }
    if (k === "fast" && within) return;
    if (k === "minnal") {
      // The sign and the band are lower than on the real one: the driver of the game must see the road, up the hill and from eleven metres before him on.
      if (!within) {
        txt(x, "KSRTC", 0.66, 0.187, 0.165, "Slab", "#1e6cb8", "center", 0.84);
        txt(x, "മിന്നൽ", 0.66, 0.335, 0.125, "ML", "#c4161c", "center", 0.56);
      }
      const band = route[0] ? 0.2 : 0.08;
      x.fillStyle = "#c4161c";
      x.fillRect(0.12, H - 0.1 - band, W - 0.24, band);
      txt(x, route[0], 0.72, H - 0.2, 0.115, "ML", "#fff");
      txt(x, route[1], 1.84, H - 0.2, 0.115, "ML", "#fff");
    } else if (k === "fast") {
      txt(x, "K S R T C", 0.66, 0.235, 0.2, "SansB", "#c4161c", "center", 0.9);
      // The white board only with a town on it; in the game the board behind the glass says where it goes.
      if (route[2]) {
        x.fillStyle = "#e8ecea";
        x.fillRect(1.36, 0.14, 0.86, 0.22);
      }
      txt(x, route[2], 1.79, 0.25, 0.15, "ML", "#1c3f80");
    } else {
      x.fillStyle = "#eef0ee";
      x.fillRect(0.12, H - 0.24, W - 0.24, 0.15);
      txt(x, "K S R T C", W / 2, H - 0.165, 0.12, "SansB", "#1c4f9a");
    }
  });
}
export function rearTex(k) {
  const q = K[k],
    S = 620,
    H = YP - Y0;
  return cv(Math.round(W * S), Math.round(H * S), (x) => {
    x.scale(S, S);
    const X = (a) => a + W / 2,
      Y = (y) => YP - y;
    x.fillStyle = q.body;
    x.fillRect(0, 0, W, H);
    x.fillStyle = q.low;
    x.fillRect(0, Y(k === "fast" ? 0.98 : YS), W, 2);
    if (k === "fast") x.fillRect(0, Y(1.76), W, 0.16);
    x.fillStyle = "#0c0e10";
    x.beginPath();
    x.roundRect(X(-0.93), Y(2.72), 1.86, 0.8, 0.1);
    x.fill();
    const g = x.createLinearGradient(0, Y(2.7), 0, Y(1.95));
    g.addColorStop(0, "#1a222a");
    g.addColorStop(1, "#0e1318");
    x.fillStyle = g;
    x.beginPath();
    x.roundRect(X(-0.88), Y(2.67), 1.76, 0.7, 0.07);
    x.fill();
    txt(x, "KSRTC", X(0), Y(2.88), 0.17, "Slab", k === "fast" ? "#b8181b" : "#1e6cb8", "center", 0.72);
    if (k === "minnal") {
      bolt(x, X(0), Y(1.42), 0.42, 1);
      disc(x, X(0), Y(1.42), 0.17, "name");
      txt(x, "Super Air Deluxe", X(0), Y(1.05), 0.12, "SerifB", "#22499a");
    } else if (q.name) txt(x, q.name, X(0), Y(1.4), 0.16, "SansB", k === "fast" ? "#b8181b" : "#1c3f80");
    if (q.no) txt(x, q.no, X(-0.78), Y(1.72), 0.12, "Anton", k === "fast" ? "#f2d63c" : "#c4161c");
    if (q.plate && realNames) {
      x.fillStyle = "#f0b41c";
      x.fillRect(X(-0.27), Y(0.67), 0.54, 0.125);
      txt(x, q.plate, X(0), Y(0.606), 0.088, "Anton", "#151515", "center", 0.47);
    }
    x.strokeStyle = "rgba(30,30,34,.4)";
    x.lineWidth = 0.01;
    x.strokeRect(X(-0.72), Y(1.8), 1.44, 0.92);
    const d = x.createLinearGradient(0, H - 0.6, 0, H);
    d.addColorStop(0, "rgba(84,70,52,0)");
    d.addColorStop(1, "rgba(84,70,52,.45)");
    x.fillStyle = d;
    x.fillRect(0, H - 0.6, W, 0.6);
  });
}
/** What the owner has allowed to be written on them (docs/decisions/0011). */
export function write(options) {
  realNames = options.realNames ?? false;
  maker = options.maker ?? false;
  route = options.route ?? ["", "", ""];
}
