"""A person's pictures and meshes as the game takes them."""

import json
import os
from pathlib import Path

import bpy
import numpy as np


def save(folder, image, title, cap, change=None):
    px = np.empty(image.size[0] * image.size[1] * 4, np.float32)
    image.pixels.foreach_get(px)
    own = bpy.data.images.new("save", image.size[0], image.size[1], alpha=True)
    own.pixels.foreach_set(px)
    image = own  # Image.copy() forgets pictures made in memory
    image.scale(min(image.size[0], cap), min(image.size[1], cap))
    px = np.empty(image.size[0] * image.size[1] * 4, np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape(-1, 4)
    if change is not None:
        px[:, :3] = np.clip(change(px[:, :3]), 0, 1)
    image.pixels.foreach_set(px.ravel())
    image.filepath_raw = os.path.join(folder, title + ".png")
    image.file_format = "PNG"
    image.save()
    return image.filepath_raw


# one object for all clothes, one for the slippers: fewer skins to move
def join(parts, kind):
    same = [o for o in parts if o.name.split(".")[0] == kind]
    if len(same) > 1:
        bpy.ops.object.select_all(action="DESELECT")
        for o in same:
            o.select_set(True)
        bpy.context.view_layer.objects.active = same[0]
        for o in same:
            for loop in list(o.data.uv_layers):
                loop.name = "UVMap" if loop == o.data.uv_layers.active else loop.name
        bpy.ops.object.join()
        for o in same[1:]:
            parts.remove(o)
    if same:
        same[0].name = kind
        same[0].data.name = kind


def write_pictures(parts, seen, suit, table, folder, name, tint, p):
    for o in parts:
        for slot in o.material_slots:
            m = slot.material
            if not m or not m.use_nodes:
                continue
            tex = [n for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image]
            tex = [n for n in tex if not any(link.to_node.type in ("NORMAL_MAP", "BUMP") for out in n.outputs for link in out.links)][:1]
            if not tex:
                continue
            key = tex[0].image.name.split(".")[0]
            if key not in seen:
                kind = o.name.split(".")[0]
                n = sum(1 for k in table if k.startswith(f"{name}_{kind}"))
                title = f"{name}_{kind}" + (str(n) if n else "")
                change = None
                if o.name == "Body":
                    t = np.array(tint if tint is not None else p["tint"])

                    def change(c, t=t):
                        return c * t

                if o.name == "Eyes":

                    def change(c):
                        return np.where(((c[:, 0] - c[:, 2]) > 0.12)[:, None], c.mean(1, keepdims=True) * np.array([0.62, 0.40, 0.27]), c)

                if o.name.startswith("Hair"):
                    g = p.get("grey", 0.0)

                    def change(c, g=g):
                        return (c.mean(1, keepdims=True) * np.array([0.42, 0.38, 0.36])) * (1 - g) + g * (
                            0.42 + c.mean(1, keepdims=True) * 1.2
                        ) * np.array([1.0, 0.99, 0.97])

                if o.name.startswith("Clothes") and suit and o == suit and p.get("whole"):
                    # the suit's blue dyed, its dark belt made brown
                    def change(c, dye=p["whole"]):
                        light = c.mean(1, keepdims=True)
                        belt = (light < 0.16) | (np.ptp(c, 1)[:, None] < 0.02) & (light < 0.24)
                        return np.where(belt, light * np.array([1.5, 0.95, 0.6]), np.array(dye) * np.clip(light / 0.33, 0.62, 1.16))

                seen[key] = title
                table[title] = "T_" + title + ".png"
                save(folder, tex[0].image, "T_" + title, 1024 if o.name.startswith(("Body",)) or m.get("fine") else 512, change)
            m.name = "was"
            m["title"] = seen[key]


def one_material_each(parts):
    names = {}
    for o in parts:  # slots with one and the same picture become one material
        for slot in o.material_slots:
            base = slot.material.get("title", slot.material.name)
            slot.material = names.setdefault(base, slot.material)
    for m in names.values():
        m.name = "x" + m.name
    for base, m in names.items():
        m.name = base
    for o in parts:  # and a mesh with several slots of one material gets one
        order = []
        [order.append(x.material) for x in o.material_slots if x.material not in order]
        index = [order.index(x.material) for x in o.material_slots]
        faces = [index[f.material_index] for f in o.data.polygons]
        o.data.materials.clear()
        [o.data.materials.append(m) for m in order]
        for f, i in zip(o.data.polygons, faces, strict=False):
            f.material_index = i


def deliver(name, p, parts, folder, suit=None, tint=None):
    """A person's pictures written out (skin tinted, hair greyed), clothes and slippers joined to one part each, and materials.json: what
    the game reads."""
    os.makedirs(folder, exist_ok=True)
    seen, table = {}, {}

    write_pictures(parts, seen, suit, table, folder, name, tint, p)

    for kind in ("Clothes", "Shoes"):
        join(parts, kind)
    one_material_each(parts)
    Path(os.path.join(folder, "materials.json")).write_text(
        json.dumps({"parts": [{"part": o.name, "textures": ["T_" + m.name + ".png" for m in o.data.materials]} for o in parts]}, indent=1),
        encoding="utf-8",
    )  # in the order of the mesh's parts: Unity is not given the names
    return parts
