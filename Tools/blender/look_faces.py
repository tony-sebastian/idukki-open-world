"""A quick look at faces before they go into Unity: each from the front, three quarters and the side.
Run:  blender -b --python Tools/blender/look_faces.py -- <out.png folder> <model folder> [<model folder> ...]        (model folders as
make_human.py writes them)"""

import math
import os
import sys

import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1 :]
out, folders = os.path.abspath(args[0]), [os.path.abspath(a) for a in args[1:]]
os.makedirs(out, exist_ok=True)
for folder in folders:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder, "SM_Character_Human_A.fbx"))
    for o in [o for o in scene.objects if o.type == "MESH"]:
        path = os.path.join(folder, f"T_Human_A_{o.name.split('.')[0]}_Albedo.png")
        m = bpy.data.materials.new(o.name)
        m.use_nodes = True
        n = m.node_tree.nodes
        b = n["Principled BSDF"]
        if os.path.exists(path):
            t = n.new("ShaderNodeTexImage")
            t.image = bpy.data.images.load(path)
            m.node_tree.links.new(t.outputs[0], b.inputs["Base Color"])
            if o.name.startswith(("Hair", "Eyebrows")):
                m.node_tree.links.new(t.outputs[1], b.inputs["Alpha"])
        b.inputs["Roughness"].default_value = 0.08 if o.name.startswith("Eyes") else 0.55
        b.inputs["Specular IOR Level"].default_value = 0.0 if o.name.startswith(("Hair", "Eyebrows")) else 0.4
        if o.name.startswith("Body"):
            b.inputs["Subsurface Weight"].default_value = 0.15
            b.inputs["Subsurface Radius"].default_value = (0.012, 0.005, 0.003)
        o.data.materials.clear()
        o.data.materials.append(m)
        for p in o.data.polygons:
            p.use_smooth = True
    body = next(o for o in scene.objects if o.name.startswith("Body"))
    bpy.context.view_layer.update()
    pts = [body.matrix_world @ v.co for v in body.data.vertices]
    top = max(p.z for p in pts)
    face = min((p for p in pts if p.z > top - 0.26), key=lambda p: p.y)
    aim = Vector((0, face.y + 0.095, top - 0.125))
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 48
    scene.cycles.use_denoising = False
    scene.render.resolution_x, scene.render.resolution_y = 400, 500
    scene.view_settings.view_transform = "Standard"
    w = bpy.data.worlds.new("w")
    scene.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.70, 0.78, 0.90, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
    sun.data.energy = 2.6
    sun.data.angle = 0.06
    sun.rotation_euler = (math.radians(48), 0, math.radians(38))
    scene.collection.objects.link(sun)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    cam.data.lens = 85
    scene.collection.objects.link(cam)
    scene.camera = cam
    for k, a in enumerate((0, 38, 88)):
        cam.location = aim + Vector((math.sin(math.radians(a)), -math.cos(math.radians(a)), 0.02)) * 1.02
        cam.rotation_euler = (aim - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(out, f"{os.path.basename(folder)}_{k}.png")
        bpy.ops.render.render(write_still=True)
