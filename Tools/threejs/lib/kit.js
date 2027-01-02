// The workshop: turns a model built freely in Three.js into what the game wants.
//   few parts      one mesh for each thing that moves, its origin at the hinge or the hub
//   few materials  named slots; every picture on one sheet (the "Livery" slot)
//   both sides     thin sheets get a real second side, because URP Lit draws one side only
// Axes of a model while it is built: metres, +Y up, +Z front, +X its LEFT side, ground at y = 0.
import * as THREE from "three";
import { RoomEnvironment } from "three/addons/environments/RoomEnvironment.js";
import { GLTFExporter } from "three/addons/exporters/GLTFExporter.js";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";

const KEPT = ["position", "normal", "uv"];

/** The same triangles seen from behind; `back` metres behind the first, so that putting corners together does not take two sides for one. */
function behind(geometry, back = 0) {
  const turned = geometry.clone();
  const at = turned.attributes.position.array;
  const out = turned.attributes.normal.array;
  for (let i = 0; i < at.length; i++) at[i] -= out[i] * back;
  for (const name of KEPT) {
    const a = turned.attributes[name];
    const n = a.itemSize;
    for (let i = 0; i < a.count; i += 3) {
      for (let k = 0; k < n; k++) {
        const second = a.array[(i + 1) * n + k];
        a.array[(i + 1) * n + k] = a.array[(i + 2) * n + k];
        a.array[(i + 2) * n + k] = second;
      }
    }
  }
  const normals = turned.attributes.normal.array;
  for (let i = 0; i < normals.length; i++) normals[i] = -normals[i];
  return turned;
}

/** One mesh as plain triangles, measured from `origin` (a Matrix4 of the world). */
function plain(mesh, origin) {
  let g = mesh.geometry.index ? mesh.geometry.toNonIndexed() : mesh.geometry.clone();
  if (!g.attributes.normal) g.computeVertexNormals();
  if (!g.attributes.uv) g.setAttribute("uv", new THREE.BufferAttribute(new Float32Array(g.attributes.position.count * 2), 2));
  for (const name of Object.keys(g.attributes)) if (!KEPT.includes(name)) g.deleteAttribute(name);
  g.morphAttributes = {};
  g.groups = [];
  const place = origin.clone().invert().multiply(mesh.matrixWorld);
  g.applyMatrix4(place);
  if (place.determinant() < 0) g = behind(g);
  if (mesh.material.side === THREE.BackSide) g = behind(g);
  if (mesh.material.side === THREE.DoubleSide) g = mergeGeometries([g, behind(g, 0.0006)]);
  return g;
}

/** Draws every picture of the model on one sheet. rects: {picture name: [x, y, width, height]} in pixels. */
function makeSheet(sheet) {
  const canvas = document.createElement("canvas");
  [canvas.width, canvas.height] = sheet.size;
  const pen = canvas.getContext("2d");
  pen.imageSmoothingQuality = "high";
  for (const [map, [x, y, w, h]] of sheet.pictures) {
    const edge = 6; // colour past the edge, so that a small version of the sheet does not mix neighbours
    pen.drawImage(map.image, x - edge, y - edge, w + 2 * edge, h + 2 * edge);
    pen.clearRect(x, y, w, h);
    pen.drawImage(map.image, x, y, w, h);
  }
  return canvas;
}

function ontoSheet(geometry, [x, y, w, h], [width, height]) {
  const uv = geometry.attributes.uv;
  for (let i = 0; i < uv.count; i++) {
    uv.setXY(i, (x + uv.getX(i) * w) / width, (y + (1 - uv.getY(i)) * h) / height); // v from the top, as GLB has it
  }
}

function slotMaterial(name, from, sheetTexture) {
  const glass = name.startsWith("Glass");
  const material = new THREE.MeshStandardMaterial({
    name,
    color: sheetTexture ? 0xffffff : from.color,
    roughness: glass ? 0.05 : (from.roughness ?? 0.5),
    metalness: from.metalness ?? 0,
    map: sheetTexture,
    transparent: glass,
    opacity: glass ? 0.3 : 1,
  });
  if (name.endsWith("Cut")) material.alphaTest = 0.5;
  return material;
}

/**
 * model = { name, parts: [{name, source, origin: Matrix4, skip?: Set}], slot(material) -> name, sheet?, points?, clips?(root) }
 * Returns { root, report, livery, clips }.
 */
export function assemble(model) {
  const root = new THREE.Group();
  root.name = model.name;
  const livery = model.sheet ? makeSheet(model.sheet) : null;
  let texture = null;
  if (livery) {
    texture = new THREE.CanvasTexture(livery);
    texture.colorSpace = THREE.SRGBColorSpace;
    texture.flipY = false;
    texture.name = `${model.name}_Livery`;
  }
  const materials = new Map();
  const report = { name: model.name, parts: {}, slots: [], points: model.points ?? {} };
  for (const part of model.parts) {
    const bySlot = new Map();
    part.source.updateWorldMatrix(true, true);
    part.source.traverse((mesh) => {
      if (!mesh.isMesh || part.skip?.has(mesh)) return;
      const slot = model.slot(mesh.material);
      const geometry = plain(mesh, part.origin);
      const rect = mesh.material.map && model.sheet?.pictures.get(mesh.material.map);
      if (rect) ontoSheet(geometry, rect, model.sheet.size);
      if (!materials.has(slot)) materials.set(slot, slotMaterial(slot, mesh.material, rect ? texture : null));
      (bySlot.get(slot) ?? bySlot.set(slot, []).get(slot)).push(geometry);
    });
    const node = new THREE.Group();
    node.name = part.name;
    part.origin.decompose(node.position, node.quaternion, node.scale);
    let triangles = 0;
    for (const [slot, pieces] of bySlot) {
      const mesh = new THREE.Mesh(mergeGeometries(pieces), materials.get(slot));
      mesh.name = `${part.name}_${slot}`;
      triangles += mesh.geometry.attributes.position.count / 3;
      node.add(mesh);
    }
    report.parts[part.name] = { triangles, slots: [...bySlot.keys()], at: toUnity(node.position) };
    root.add(node);
  }
  report.slots = [...materials.keys()];
  report.materials = Object.fromEntries(
    [...materials].map(([slot, m]) => [
      slot,
      { colour: `#${m.color.getHexString()}`, smoothness: Number((1 - m.roughness).toFixed(2)), metallic: m.metalness },
    ]),
  );
  const room = new THREE.Box3().setFromObject(root);
  report.size = room
    .getSize(new THREE.Vector3())
    .toArray()
    .map((v) => Number(v.toFixed(3)));
  report.middle = room.getCenter(new THREE.Vector3()).toArray();
  return { root, report, livery, clips: model.clips?.(root) ?? [] };
}

/** Where a point of the model lies in a prefab of the game: x right, y up, z forward. */
export const toUnity = (p) => [-p.x, p.y, p.z].map((v) => Number(v.toFixed(3)) || 0);

/** A movement as keys, 30 a second. turn(seconds) gives the Euler angles of the part, from rest. */
export function bake(root, name, seconds, turns) {
  const tracks = Object.entries(turns).map(([part, turn]) => {
    const rest = root.getObjectByName(part).quaternion.clone();
    const times = [];
    const values = [];
    for (let i = 0; i <= seconds * 30; i++) {
      times.push(i / 30);
      const now = new THREE.Quaternion().setFromEuler(new THREE.Euler(...turn(i / 30)));
      values.push(...rest.clone().multiply(now).toArray());
    }
    return new THREE.QuaternionKeyframeTrack(`${part}.quaternion`, times, values);
  });
  return new THREE.AnimationClip(name, seconds, tracks);
}

const toBase64 = (buffer) =>
  new Promise((done) => {
    const reader = new FileReader();
    reader.onload = () => done(reader.result.split(",")[1]);
    reader.readAsDataURL(new Blob([buffer]));
  });

export async function exportGlb({ root, clips }) {
  return toBase64(await new GLTFExporter().parseAsync(root, { binary: true, animations: clips, maxTextureSize: 4096 }));
}

let renderer;
/** A picture of the finished file, read back, so that it shows what was really exported. view: {from, at, fov, size, turn} */
export async function picture(glb, view) {
  const [width, height] = view.size ?? [1000, 700];
  renderer ??= new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
  renderer.shadowMap.enabled = true;
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.setSize(width, height);
  const scene = new THREE.Scene();
  scene.background = new THREE.Color(0xb8c6d0);
  scene.environment = new THREE.PMREMGenerator(renderer).fromScene(new RoomEnvironment(), 0.04).texture;
  scene.environmentIntensity = 0.6;
  const sun = new THREE.DirectionalLight(0xfff2dd, 2.4);
  sun.position.set(8, 14, 12);
  sun.castShadow = true;
  Object.assign(sun.shadow.camera, { left: -12, right: 12, top: 12, bottom: -12 });
  sun.shadow.mapSize.set(2048, 2048);
  sun.shadow.bias = -0.0004;
  sun.shadow.normalBias = 0.03;
  const ground = new THREE.Mesh(
    new THREE.PlaneGeometry(600, 600).rotateX(-Math.PI / 2),
    new THREE.MeshStandardMaterial({ color: 0x77787a }),
  );
  ground.receiveShadow = true;
  const bytes = Uint8Array.from(atob(glb), (c) => c.charCodeAt(0));
  const model = (await new GLTFLoader().parseAsync(bytes.buffer, "")).scene;
  model.traverse((o) => {
    if (o.isMesh) {
      o.castShadow = !o.material.transparent;
      o.receiveShadow = true;
    }
  });
  for (const [part, angles] of Object.entries(view.turn ?? {})) model.getObjectByName(part).rotation.set(...angles);
  scene.add(sun, ground, model);
  const camera = new THREE.PerspectiveCamera(view.fov ?? 35, width / height, 0.05, 300);
  camera.position.set(...view.from);
  camera.lookAt(...view.at);
  renderer.render(scene, camera);
  return renderer.domElement.toDataURL("image/jpeg", 0.92);
}
