"""ECHO VAULT M4: reproducible meter-scale hard-surface source, FBX delivery and visual QA renders."""
import bpy
import bmesh
import hashlib
import json
import math
import os
import sys
from pathlib import Path
from mathutils import Vector

OUTPUT = Path(__file__).resolve().parent
PORTABLE = OUTPUT / "Portable"
PREVIEWS = OUTPUT / "Previews"
COLORS = {
    "M4_Titanium": ((0.42, 0.52, 0.61, 1), 0.82, 0.3, 0),
    "M4_Armor": ((0.035, 0.075, 0.105, 1), 0.65, 0.38, 0),
    "M4_Ceramic": ((0.72, 0.85, 0.88, 1), 0.35, 0.26, 0),
    "M4_Rubber": ((0.012, 0.019, 0.027, 1), 0.1, 0.68, 0),
    "M4_Brass": ((0.57, 0.28, 0.06, 1), 0.8, 0.27, 0),
    "M4_Caution": ((0.98, 0.52, 0.055, 1), 0.25, 0.4, 0),
    "M4_Emit_Cyan": ((0.06, 0.78, 1.0, 1), 0.25, 0.23, 2.5),
    "M4_Emit_Amber": ((1.0, 0.38, 0.025, 1), 0.25, 0.23, 2.0),
    "M4_Emit_Red": ((1.0, 0.06, 0.08, 1), 0.25, 0.23, 2.0),
    "M4_Emit_Violet": ((0.53, 0.15, 1.0, 1), 0.25, 0.23, 2.4),
    "M4_Emit_White": ((0.65, 0.95, 1.0, 1), 0.25, 0.23, 1.5),
}
MATERIALS = {}
ROOTS = []


# Unity 의미 좌표를 Blender의 X-right/+Y-forward/Z-up 좌표로 변환합니다.
def xyz(point):
    return Vector((point[0], point[2], point[1]))


# 공통 PBR 재질과 명명된 발광 슬롯을 만들어 Blender와 Unity의 매핑을 고정합니다.
def make_materials():
    for name, (color, metallic, roughness, emission) in COLORS.items():
        material = bpy.data.materials.new(name)
        material.diffuse_color = color
        material.use_nodes = True
        shader = material.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Base Color"].default_value = color
        shader.inputs["Metallic"].default_value = metallic
        shader.inputs["Roughness"].default_value = roughness
        shader.inputs["Emission Color"].default_value = color
        shader.inputs["Emission Strength"].default_value = emission
        MATERIALS[name] = material


# 게임에서 회전/이동할 피벗 또는 개별 모델의 원점 루트를 만듭니다.
def empty(name, parent=None, position=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(obj)
    obj.parent = parent
    obj.location = xyz(position)
    obj.empty_display_size = 0.15
    return obj


# 메시 이름, 상위 피벗, PBR 재질과 적용된 베벨을 일관되게 설정합니다.
def finish(obj, name, position, material, parent, bevel=0):
    obj.name = name
    obj.parent = parent
    obj.location = xyz(position)
    obj.data.materials.clear()
    obj.data.materials.append(MATERIALS[material])
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        modifier = obj.modifiers.new("Manufactured edge radius", "BEVEL")
        modifier.width = bevel
        modifier.segments = 3
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        normal = obj.modifiers.new("Weighted face normals", "WEIGHTED_NORMAL")
        normal.keep_sharp = True
        bpy.ops.object.modifier_apply(modifier=normal.name)
    return obj


# 실제 미터 치수의 모서리가 둥근 장갑판 또는 구조 부품을 만듭니다.
def box(name, position, size, material, parent, bevel=0.035):
    bpy.ops.mesh.primitive_cube_add(size=1)
    obj = bpy.context.object
    obj.dimensions = (size[0], size[2], size[1])
    return finish(obj, name, position, material, parent, min(bevel, min(size) * 0.25))


# 수직 원통형 하우징·받침 또는 베어링을 만듭니다.
def cylinder(name, position, radius, depth, material, parent, vertices=32):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth)
    return finish(bpy.context.object, name, position, material, parent, min(0.025, depth * 0.15))


# 두 기준점을 연결하는 축·지지대·포신을 만듭니다.
def strut(name, start, end, radius, material, parent):
    delta = xyz(end) - xyz(start)
    obj = cylinder(name, tuple((a + b) * 0.5 for a, b in zip(start, end)), radius, delta.length, material, parent, 20)
    obj.rotation_euler = delta.to_track_quat("Z", "Y").to_euler()
    return obj


# 팬 덕트, 코어 링과 전력 코일에 사용할 부드러운 환형 메시를 만듭니다.
def torus(name, position, radius, thickness, material, parent, tilt=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_segments=40, minor_segments=10, major_radius=radius, minor_radius=thickness)
    obj = finish(bpy.context.object, name, position, material, parent)
    obj.rotation_euler = tuple(math.radians(angle) for angle in tilt)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


# 쐐기 모양의 드론 동체처럼 구분되는 저폴리 장갑 실루엣을 직접 작성합니다.
def wedge(name, position, width, length, height, material, parent):
    outline = [(-0.34 * width, -0.5 * length), (0.34 * width, -0.5 * length),
               (0.5 * width, -0.2 * length), (0.36 * width, 0.34 * length),
               (0.18 * width, 0.5 * length), (-0.18 * width, 0.5 * length),
               (-0.36 * width, 0.34 * length), (-0.5 * width, -0.2 * length)]
    vertices = [xyz((x, y, z)) for y in (-height * 0.5, height * 0.5) for x, z in outline]
    faces = [tuple(reversed(range(8))), tuple(range(8, 16))]
    faces += [(i, (i + 1) % 8, (i + 1) % 8 + 8, i + 8) for i in range(8)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    editable = bmesh.new()
    editable.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
    editable.to_mesh(mesh)
    editable.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    return finish(obj, name, position, material, parent, 0.04)


# 각 구조판 위에 최소 개수의 체결 볼트를 배치합니다.
def bolts(parent, y, corners, material="M4_Titanium"):
    for index, (x, z) in enumerate(corners):
        cylinder("Fastener_%02d" % index, (x, y, z), 0.042, 0.025, material, parent, 8)


# 고정 받침과 회전 결정/링으로 이루어진 에코 코어를 제작합니다.
def build_core():
    root = empty("EchoCore")
    cylinder("Octagonal_Base", (0, 0.12, 0), 0.8, 0.24, "M4_Armor", root, 8)
    cylinder("Pedestal_Rim", (0, 0.28, 0), 0.65, 0.09, "M4_Titanium", root, 8)
    cylinder("Signal_Base", (0, 0.36, 0), 0.5, 0.09, "M4_Emit_Cyan", root)
    for angle in (0, 120, 240):
        radians = math.radians(angle)
        x, z = math.sin(radians), math.cos(radians)
        strut("Containment_Arm", (x * 0.61, 0.27, z * 0.61), (x * 0.72, 1.08, z * 0.72), 0.065, "M4_Ceramic", root)
    rotor = empty("CoreRotor", root, (0, 1.18, 0))
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.38)
    crystal = finish(bpy.context.object, "Signal_Crystal", (0, 0, 0), "M4_Emit_Cyan", rotor)
    crystal.scale = (0.9, 0.9, 1.5)
    torus("Containment_Ring_A", (0, 0, 0), 0.68, 0.045, "M4_Titanium", rotor, (52, 0, 0))
    torus("Signal_Ring_B", (0, 0, 0), 0.62, 0.025, "M4_Emit_Violet", rotor, (0, 52, 0))
    torus("Equator_Ring", (0, 0, 0), 0.48, 0.035, "M4_Brass", rotor)
    return root


# 전방 렌즈와 네 덕트 팬이 명확한 부유 드론을 제작합니다.
def build_drone():
    root = empty("PlayerDrone")
    wedge("Lower_Hull", (0, 0, 0), 1.0, 1.4, 0.29, "M4_Armor", root)
    wedge("Ceramic_Shell", (0, 0.17, -0.07), 0.89, 1.14, 0.19, "M4_Ceramic", root)
    wedge("Dorsal_Sensor", (0, 0.3, 0.05), 0.3, 0.7, 0.07, "M4_Armor", root)
    for x in (-0.72, 0.72):
        for z in (-0.43, 0.43):
            strut("Fan_Arm", (x * 0.3, 0, z * 0.5), (x, 0, z), 0.065, "M4_Titanium", root)
            torus("Duct_Guard", (x, 0, z), 0.27, 0.065, "M4_Armor", root)
            torus("Signal_Duct", (x, 0.055, z), 0.27, 0.016, "M4_Emit_Cyan", root)
            cylinder("Fan_Hub", (x, 0, z), 0.065, 0.095, "M4_Titanium", root)
            for angle in (0, 60, 120):
                blade = box("Fan_Blade", (x, 0, z), (0.42, 0.025, 0.045), "M4_Titanium", root, 0.007)
                blade.rotation_euler.z = math.radians(angle)
    strut("Front_Lens_Housing", (0, 0.09, 0.55), (0, 0.09, 0.72), 0.13, "M4_Armor", root)
    strut("Signal_Forward_Lens", (0, 0.09, 0.719), (0, 0.09, 0.73), 0.085, "M4_Emit_Cyan", root)
    for x in (-0.19, 0.19):
        box("Signal_Running_Light", (x, 0.276, 0.28), (0.06, 0.02, 0.34), "M4_Emit_White", root, 0.01)
    for z in (-0.3, -0.22, -0.14):
        box("Thermal_Vent", (0, 0.285, z), (0.42, 0.025, 0.03), "M4_Rubber", root, 0.005)
    bolts(root, 0.284, [(-0.3, -0.3), (0.3, -0.3), (-0.24, 0.25), (0.24, 0.25)])
    empty("Muzzle", root, (0, 0.09, 0.95))
    return root


# 쌍 마스트·절연 코일·상태창으로 읽히는 전력 중계기를 제작합니다.
def build_relay():
    root = empty("PowerRelay")
    box("Foundation", (0, 0.11, 0), (1.18, 0.22, 1.04), "M4_Armor", root, 0.07)
    box("Switchgear", (0, 0.43, 0), (0.82, 0.48, 0.76), "M4_Titanium", root)
    for x in (-0.48, 0.48):
        box("Ceramic_Mast", (x, 1.13, 0), (0.2, 1.9, 0.28), "M4_Ceramic", root)
        box("Mast_Inset", (x, 1.15, 0.155), (0.09, 1.35, 0.025), "M4_Armor", root, 0.009)
        box("Signal_Mast", (x, 1.48, 0.18), (0.052, 0.53, 0.024), "M4_Emit_Amber", root, 0.005)
    cylinder("Induction_Spine", (0, 1.16, 0), 0.12, 1.25, "M4_Brass", root)
    for y in (0.84, 1.16, 1.48):
        cylinder("Insulated_Coil", (0, y, 0), 0.34, 0.17, "M4_Rubber", root)
        torus("Signal_Coil", (0, y + 0.06, 0), 0.32, 0.035, "M4_Emit_Amber", root)
    box("Bridge_Cap", (0, 2.08, 0), (1.24, 0.16, 0.36), "M4_Caution", root)
    box("Status_Screen_Bezel", (0, 0.55, 0.4), (0.47, 0.27, 0.08), "M4_Armor", root)
    box("Signal_Status", (0, 0.55, 0.447), (0.35, 0.15, 0.014), "M4_Emit_Amber", root, 0.005)
    bolts(root, 0.235, [(-0.43, -0.34), (0.43, -0.34), (-0.43, 0.34), (0.43, 0.34)])
    empty("InteractionAnchor", root, (0, 0.6, 0.55))
    return root


# 고정 지지대 위에서 Head만 회전하는 적색 펄스 포탑을 제작합니다.
def build_turret():
    root = empty("SecurityTurret")
    cylinder("Base_Foot", (0, 0.12, 0), 0.63, 0.24, "M4_Armor", root, 8)
    for angle in (45, 135, 225, 315):
        x, z = math.sin(math.radians(angle)), math.cos(math.radians(angle))
        strut("Stabilizer", (x * 0.48, 0.13, z * 0.48), (x * 0.31, 0.65, z * 0.31), 0.09, "M4_Titanium", root)
    cylinder("Bearing_Column", (0, 0.62, 0), 0.24, 0.83, "M4_Titanium", root)
    cylinder("Azimuth_Bearing", (0, 1.07, 0), 0.38, 0.18, "M4_Rubber", root)
    head = empty("Head", root, (0, 1.23, 0))
    wedge("Turret_Armor", (0, 0.04, -0.04), 0.96, 0.94, 0.42, "M4_Armor", head)
    for x in (-0.36, 0.36):
        box("Armor_Cheek", (x, 0.1, -0.03), (0.14, 0.31, 0.7), "M4_Ceramic", head)
    strut("Barrel_Rear", (0, 0.04, 0.2), (0, 0.04, 0.79), 0.13, "M4_Titanium", head)
    strut("Barrel_Jacket", (0, 0.04, 0.65), (0, 0.04, 0.93), 0.18, "M4_Armor", head)
    strut("Signal_Muzzle", (0, 0.04, 0.93), (0, 0.04, 0.95), 0.09, "M4_Emit_Red", head)
    box("Signal_Threat", (0, 0.264, -0.08), (0.5, 0.025, 0.085), "M4_Emit_Red", head, 0.008)
    box("Optic_Pod", (-0.31, 0.24, 0.27), (0.23, 0.16, 0.2), "M4_Titanium", head)
    box("Signal_Optic", (-0.31, 0.24, 0.378), (0.16, 0.09, 0.016), "M4_Emit_Red", head, 0.005)
    empty("Muzzle", head, (0, 0.04, 1.02))
    return root


# 양면 신호·고정 문틀과 상부에 접히는 독립 셔터를 가진 3m 통로용 비상문을 제작합니다.
def build_gate():
    root = empty("EmergencyGate")
    for x in (-1.36, 1.36):
        box("Frame_Pillar", (x, 1.4, 0), (0.28, 2.8, 0.68), "M4_Titanium", root, 0.055)
        box("Frame_Track", (x * 0.92, 1.3, 0), (0.055, 2.55, 0.3), "M4_Rubber", root, 0.008)
        for side in (-1, 1):
            box("Frame_Armor", (x, 1.0, side * 0.38), (0.22, 1.8, 0.12), "M4_Armor", root)
            box("Signal_Lock", (x, 2.05, side * 0.365), (0.14, 0.58, 0.065), "M4_Emit_Amber", root)
            for y in (0.35, 0.59, 0.83):
                box("Safety_Marking", (x, y, side * 0.454), (0.19, 0.075, 0.012), "M4_Caution", root, 0.003)
    box("Drive_Housing", (0, 2.94, 0), (3.0, 0.38, 0.86), "M4_Armor", root, 0.075)
    box("Drive_Cover", (0, 3.16, 0), (2.43, 0.12, 0.74), "M4_Titanium", root)
    for side in (-1, 1):
        box("Signal_Header", (0, 2.94, side * 0.444), (1.5, 0.09, 0.025), "M4_Emit_Amber", root, 0.01)
    box("Signal_DriveTop", (0, 3.216, 0), (1.5, 0.014, 0.12), "M4_Emit_Amber", root, 0.004)
    panel = empty("Panel", root)
    shutter = empty("ShutterVisual", panel)
    box("Shutter_Backplate", (0, 1.3, 0), (2.46, 2.6, 0.28), "M4_Rubber", shutter, 0.012)
    for index in range(6):
        y = 0.245 + index * 0.42
        box("Shutter_Slat_%02d" % index, (0, y, 0.04), (2.4, 0.37, 0.28), "M4_Armor", shutter)
        for side in (-1, 1):
            box("Slat_Edge", (0, y + 0.155, side * 0.19), (2.33, 0.025, 0.025), "M4_Titanium", shutter, 0.004)
    for side in (-1, 1):
        for x in (-0.73, 0, 0.73):
            stripe = box("Caution_Chevron", (x, 1.33, side * 0.201), (0.16, 0.65, 0.014), "M4_Caution", shutter, 0.003)
            stripe.rotation_euler.y = math.radians(35 * side)
    return root


# 공용 카트리지/압력 셀 세트의 선택 정보 캐시를 제작합니다.
def build_cache():
    root = empty("DataCache")
    box("Case_Base", (0, 0.18, 0), (1.03, 0.36, 0.88), "M4_Armor", root, 0.09)
    box("Recessed_Bed", (0, 0.38, 0), (0.85, 0.08, 0.68), "M4_Rubber", root)
    for x in (-0.27, 0, 0.27):
        box("Memory_Cartridge", (x, 0.47, 0), (0.21, 0.22, 0.56), "M4_Titanium", root)
        box("Signal_Data", (x, 0.59, 0.04), (0.10, 0.035, 0.36), "M4_Emit_Violet", root, 0.01)
    for x in (-0.52, 0.52):
        box("Case_Handle", (x, 0.34, 0), (0.1, 0.14, 0.52), "M4_Ceramic", root)
    bolts(root, 0.385, [(-0.4, -0.32), (0.4, -0.32), (-0.4, 0.32), (0.4, 0.32)])
    empty("InteractionAnchor", root, (0, 0.6, 0))
    return root


# 같은 패밀리의 수직 위험 전력 셀을 제작합니다.
def build_cell():
    root = empty("PowerCell")
    cylinder("Pressure_Vessel", (0, 0.63, 0), 0.32, 1.06, "M4_Armor", root, 24)
    for y in (0.12, 1.17):
        cylinder("Case_Collar", (0, y, 0), 0.4, 0.19, "M4_Titanium", root, 12)
        torus("Warning_Rim", (0, y + 0.035, 0), 0.37, 0.028, "M4_Caution", root)
    for angle in range(0, 360, 60):
        radians = math.radians(angle)
        x, z = math.sin(radians), math.cos(radians)
        strut("Containment_Rib", (x * 0.35, 0.2, z * 0.35), (x * 0.35, 1.08, z * 0.35), 0.034, "M4_Ceramic", root)
        strut("Signal_Charge", (x * 0.29, 0.34, z * 0.29), (x * 0.29, 0.94, z * 0.29), 0.045, "M4_Emit_Amber", root)
    cylinder("Pressure_Cap", (0, 1.32, 0), 0.23, 0.12, "M4_Rubber", root, 12)
    box("Lift_Bridge", (0, 1.43, 0), (0.55, 0.08, 0.12), "M4_Titanium", root)
    return root


# 모델과 하위 피벗/메시를 재귀적으로 수집합니다.
def descendants(root):
    return [root] + [child for direct in root.children for child in descendants(direct)]


# 선택 모델만 원점에서 FBX로 내보내고 휴대 가능한 슬롯·메시·피벗 증거를 기록합니다.
def export_model(root):
    bpy.ops.object.select_all(action="DESELECT")
    objects = descendants(root)
    # 회전/배율은 메시 정점에 적용해 FBX 축 보정과 중첩 피벗 회전의 이중 적용을 방지합니다.
    for obj in objects:
        if obj.type != "MESH":
            continue
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = PORTABLE / (root.name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"EMPTY", "MESH"},
                             apply_unit_scale=True, global_scale=1.0, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_anim=False, add_leaf_bones=False,
                             bake_space_transform=False,
                             use_mesh_modifiers=True, mesh_smooth_type="FACE", path_mode="COPY")
    meshes = [obj for obj in objects if obj.type == "MESH"]
    triangles = 0
    for obj in meshes:
        obj.data.calc_loop_triangles()
        triangles += len(obj.data.loop_triangles)
    return {"name": root.name, "file": path.name, "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
            "triangles": triangles, "meshCount": len(meshes), "unit": "meter",
            "anchors": [obj.name for obj in objects if obj.type == "EMPTY"],
            "materials": sorted({slot.material.name for obj in meshes for slot in obj.material_slots})}


# 이미지 검수용 정사영 카메라와 3점 스튜디오 조명을 구성합니다.
def setup_render():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 960
    scene.render.resolution_y = 960
    scene.render.resolution_percentage = 100
    scene.world.color = (0.14, 0.14, 0.14)
    scene.view_settings.view_transform = "AgX"
    scene.render.image_settings.file_format = "PNG"
    bpy.ops.object.camera_add()
    camera = bpy.context.object
    camera.name = "QA_Camera"
    camera.data.type = "ORTHO"
    scene.camera = camera
    for name, position, energy, size, color in (
            ("QA_Key", (3, 5, 4), 1300, 5, (0.8, 0.92, 1.0)),
            ("QA_Fill", (-4, 3, 1), 950, 4, (0.48, 0.73, 1.0)),
            ("QA_Rim", (0, 4, -4), 1650, 3, (1.0, 0.64, 0.36))):
        bpy.ops.object.light_add(type="AREA", location=xyz(position))
        light = bpy.context.object
        light.name = name
        light.data.energy = energy
        light.data.shape = "DISK"
        light.data.size = size
        light.data.color = color
        light.rotation_euler = (xyz((0, 1, 0)) - light.location).to_track_quat("-Z", "Y").to_euler()
    floor_mat = bpy.data.materials.new("QA_Background")
    floor_mat.diffuse_color = (0.018, 0.032, 0.047, 1)
    floor_mat.use_nodes = True
    floor_mat.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = floor_mat.diffuse_color
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -0.28))
    bpy.context.object.name = "QA_Ground"
    bpy.context.object.data.materials.append(floor_mat)
    return camera


# 각 모델을 개별 스튜디오 뷰와 대표 탑다운 각도로 렌더링해 육안 검수 증거를 만듭니다.
def render_models(camera):
    scene = bpy.context.scene
    for root in ROOTS:
        for candidate in ROOTS:
            for obj in descendants(candidate):
                obj.hide_render = candidate != root
        tall = root.name == "EmergencyGate"
        target = xyz((0, 1.45 if tall else (0.02 if root.name == "PlayerDrone" else 0.85), 0))
        camera.data.ortho_scale = 4.25 if tall else 2.85
        for suffix, offset in (("studio", Vector((4, 6, 3.4))), ("topdown", Vector((0, 4.5, 6.4)))):
            camera.location = target + offset
            camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
            scene.render.filepath = str(PREVIEWS / (root.name + "_" + suffix + ".png"))
            bpy.ops.render.render(write_still=True)
    for root in ROOTS:
        for obj in descendants(root):
            obj.hide_render = False


# 원본 모델을 안전한 E: 경로에 제작하고 .blend/FBX/manifest/렌더를 순서대로 저장합니다.
def main():
    if OUTPUT.drive.upper() != "E:" or os.environ.get("TEMP", "").upper() != "E:\\CODEXTEMP":
        raise RuntimeError("M4 authoring output and temporary files must remain on E:")
    PORTABLE.mkdir(parents=True, exist_ok=True)
    PREVIEWS.mkdir(parents=True, exist_ok=True)
    bpy.context.preferences.filepaths.temporary_directory = "E:/CodexTemp"
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0
    make_materials()
    for builder in (build_core, build_drone, build_relay, build_turret, build_gate, build_cache, build_cell):
        ROOTS.append(builder())
    bpy.context.view_layer.update()
    entries = [export_model(root) for root in ROOTS]
    (PORTABLE / "manifest.json").write_text(json.dumps({"schemaVersion": 1, "collection": "ECHO VAULT M4",
        "blender": bpy.app.version_string, "source": "../HeroAssets.blend", "axis": "Y-up / +Z-forward in Unity",
        "assets": entries, "materials": {name: {"color": value[0], "metallic": value[1],
            "roughness": value[2], "emissionStrength": value[3]} for name, value in COLORS.items()}}, indent=2), encoding="utf-8")
    camera = setup_render()
    if "--skip-renders" not in sys.argv:
        render_models(camera)
    for index, root in enumerate(ROOTS):
        root.location = Vector(((index % 4) * 4.5, (index // 4) * 5, 0))
    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT / "HeroAssets.blend"))
    print("ECHO_VAULT_M4_AUTHORING_COMPLETE " + json.dumps(entries))


if __name__ == "__main__":
    main()
