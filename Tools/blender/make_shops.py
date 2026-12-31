"""Build the insides of the shops of a Kerala bazaar, one room for each trade, and export them as FBX.

Run:  blender -b -P Tools/blender/make_shops.py -- <folder of fetch_shop_models.py, with fields.json of make_shop_atlas.py> <output folder>
[room ...]
Blender axes: +Y is the front (the road), +Z up. The origin is on the floor in the middle of the open front; a room reaches from x = -1.45
to 1.45 and back to y = -3.5, and what stands
outside under the awning reaches to y = 1.2. Files: SM_Shop_<Room>.fbx with the mesh SM_Shop_<Room> (materials Things and Glass) and
SM_Shop_<Room>_Solid, the few boxes one bumps into
(left out where there are none: Unity warns of an empty mesh).
Everything uses the one picture sheet T_Shop_Things, so a room is one draw call, two with its glass. Scanned models are thinned to what is
needed at two metres.
"""

import json
import math
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
from shop_food import bakery, cool_bar, meals, provision, tea_, tea_two
from shop_kit import BACK, GLASS, ONLY, OUT, THINGS, R, Room
from shop_market import fish, sacks, vegetables
from shop_street import camp, fan_, lamp, load, petty_shop, shed, tree_seat, well
from shop_trades import barber, counter_, footwear, furniture, medicals, reading, stationery, textiles
from shop_workshops import hardware, vessels, workshop

os.makedirs(OUT, exist_ok=True)


ROOMS = {
    "Tea": tea_,
    "Tea2": tea_two,
    "Bakery": bakery,
    "Barber": barber,
    "Stationery": stationery,
    "Provision": provision,
    "Vegetables": vegetables,
    "Meals": meals,
    "Medicals": medicals,
    "Textiles": textiles,
    "Sacks": sacks,
    "Hardware": hardware,
    "Fish": fish,
    "Footwear": footwear,
    "Reading": reading,
    "Workshop": workshop,
    "CoolBar": cool_bar,
    "Vessels": vessels,
    "Counter": counter_,
    "Furniture": furniture,
    "Shed": shed,
    "Well": well,
    "Lamp": lamp,
    "TreeSeat": tree_seat,
    "PettyShop": petty_shop,
    "Camp": camp,
    "Fan": fan_,
    "Load": load,
}
if __name__ == "__main__":
    spots = {}
    made = {}
    for k, (name, build) in enumerate(ROOMS.items()):
        if ONLY and name not in ONLY and "pictures" not in ONLY:
            continue
        R.seed(100 + k)
        room = Room(name)
        spots[name] = build(room)
        made[name] = room.save()
        for who, (x, y) in spots[name].items():  # nobody stands in the furniture
            for x0, x1, y0, y1, z0, z1 in room.solid:
                if z1 > 0.35 and z0 < 1.6 and x0 - 0.27 < x < x1 + 0.27 and y0 - 0.27 < y < y1 + 0.27:
                    print(
                        f"SPOT {name}: the {who} at {x}, {y} stands in the thing at x {x0:.2f}..{x1:.2f}, y {y0:.2f}..{y1:.2f}, up to "
                        f"{z1:.2f}"
                    )
    print("SPOTS", json.dumps({k: v for k, v in spots.items() if v}))
    if os.environ.get("PICTURES"):  # look at them: one picture of each, from where a customer stands
        sc = bpy.context.scene
        sc.render.engine = "BLENDER_WORKBENCH"
        sc.render.resolution_x, sc.render.resolution_y = 640, 560
        sc.display.shading.light = "STUDIO"
        sc.display.shading.color_type = "TEXTURE"
        sc.display.shading.show_shadows = True
        sc.display.shading.show_cavity = True
        img = bpy.data.images.load(os.path.abspath(OUT + "/T_Shop_Things_Albedo.png"))
        THINGS.use_nodes = True
        n = THINGS.node_tree.nodes.new("ShaderNodeTexImage")
        n.image = img
        THINGS.node_tree.nodes.active = n
        GLASS.diffuse_color = (0.8, 0.9, 0.95, 0.15)
        GLASS.use_nodes = False
        wall = bpy.data.materials.new("Wall")
        wall.diffuse_color = (0.75, 0.8, 0.7, 1)
        w = Room("Walls")
        w.m = []
        w.box(-1.47, 1.47, BACK - 0.02, BACK, 0, 3.0, lambda u, v: (0, 0))
        w.box(-1.47, -1.455, BACK, 0, 0, 3, lambda u, v: (0, 0))
        w.box(1.455, 1.47, BACK, 0, 0, 3, lambda u, v: (0, 0))
        w.box(-2, 2, BACK, 2, -0.05, 0, lambda u, v: (0, 0))
        me = bpy.data.meshes.new("w")
        me.from_pydata(w.v, [], w.f)
        me.materials.append(wall)
        o = bpy.data.objects.new("w", me)
        bpy.context.collection.objects.link(o)
        if not spots[name]:
            o.hide_render = True  # what stands free is looked at without the walls
        c = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
        c.data.lens_unit = "FOV"
        c.data.angle = math.radians(62)
        c.location = (0.35, 3.3, 1.65)
        c.rotation_euler = (Vector((0, -1, 1.15)) - c.location).to_track_quat("-Z", "Y").to_euler()
        bpy.context.collection.objects.link(c)
        sc.camera = c
        for name, o in made.items():
            [setattr(q, "hide_render", q is not o) for q in made.values()]
            [setattr(q, "hide_render", True) for q in bpy.data.objects if q.name.endswith("_Solid")]
            sc.render.filepath = f"{os.environ['PICTURES']}/{name}.png"
            bpy.ops.render.render(write_still=True)
