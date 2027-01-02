// The sheets of the front, the windscreen and the back of a state bus.

import { bolt, disc, K, poly, realNames, route, txt } from "./livery.js";
import { cv, W, Y0, YP, YS } from "./measures.js";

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
