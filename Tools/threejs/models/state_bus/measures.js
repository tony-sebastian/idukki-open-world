// Measures of the state buses, in metres; front +Z, left (door) side +X, ground y = 0. And what every file of the model needs.
import * as THREE from "three";
export const L = 10.7,
  W = 2.5,
  FA = L / 2 - 1.97,
  RA = FA - 5.65,
  YR = 0.51;
export const Y0 = 0.36,
  YS = 0.8,
  YB = 1.92,
  YT = 2.8,
  YP = 3.1,
  CR = 0.3;
export const std = (c, o = {}) => new THREE.MeshStandardMaterial({ color: c, roughness: 0.4, metalness: 0, ...o });
export const FONTS = { Slab: "AlfaSlabOne", Anton: "Anton", SerifB: "DMSerifText", SansB: "ArchivoBlack", ML: "BalooChettan2" };
export async function loadFonts() {
  for (const [name, file] of Object.entries(FONTS)) {
    const face = new FontFace(name, `url(./fonts/${file}.ttf)`);
    await face.load();
    document.fonts.add(face);
  }
}
export const cv = (w, h, fn) => {
  const c = document.createElement("canvas");
  c.width = w;
  c.height = h;
  fn(c.getContext("2d"), w, h);
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace;
  t.anisotropy = 16;
  return t;
};
