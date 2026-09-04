"""ECHO VAULT M8: reproducible modular hard-surface environment kit and Unity FBX delivery."""

import bpy
import hashlib
import json
import math
import os
import shutil
import sys
from pathlib import Path
from mathutils import Vector


OUTPUT = Path(__file__).resolve().parent
PROJECT_ROOT = OUTPUT.parents[1]
PORTABLE = OUTPUT / "Portable"
PREVIEWS = OUTPUT / "Previews"
UNITY_MODELS = PROJECT_ROOT / "Assets" / "Game" / "Art" / "M8" / "Models"
COLORS = {
    "M4_Titanium": ((0.42, 0.52, 0.61, 1), 0.82, 0.30, 0.0),
    "M4_Armor": ((0.035, 0.075, 0.105, 1), 0.65, 0.38, 0.0),
    "M4_Ceramic": ((0.72, 0.85, 0.88, 1), 0.35, 0.26, 0.0),
    "M4_Rubber": ((0.012, 0.019, 0.027, 1), 0.10, 0.68, 0.0),
    "M4_Brass": ((0.57, 0.28, 0.06, 1), 0.80, 0.27, 0.0),
    "M4_Caution": ((0.98, 0.52, 0.055, 1), 0.25, 0.40, 0.0),
    "M4_Emit_Cyan": ((0.06, 0.78, 1.0, 1), 0.25, 0.23, 3.2),
    "M4_Emit_Amber": ((1.0, 0.38, 0.025, 1), 0.25, 0.23, 2.6),
    "M4_Emit_White": ((0.65, 0.95, 1.0, 1), 0.25, 0.23, 2.0),
}
MATERIALS = {}
ROOTS = []


# Unity 의미 좌표를 Blender X-right/Y-forward/Z-up 좌표로 변환합니다.
def xyz(point):
    return Vector((point[0], point[2], point[1]))


# M4와 이름이 같은 PBR 슬롯을 구성해 Unity 재질 remap을 안정적으로 유지합니다.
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


# 개별 FBX의 원점과 자식 계층을 소유할 빈 루트를 만듭니다.
def empty(name, parent=None, position=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(obj)
    obj.parent = parent
    obj.location = xyz(position)
    obj.empty_display_size = 0.15
    return obj


# 메시 이름·위치·재질과 제조형 베벨을 공통 규칙으로 적용합니다.
def finish(obj, name, position, material, parent, bevel=0.0):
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


# 실제 미터 치수의 둥근 구조판·프레임·표시 막대를 만듭니다.
def box(name, position, size, material, parent, bevel=0.025):
    bpy.ops.mesh.primitive_cube_add(size=1)
    obj = bpy.context.object
    obj.dimensions = (size[0], size[2], size[1])
    return finish(obj, name, position, material, parent, min(bevel, min(size) * 0.24))


# 수직 압력 용기나 체결부에 사용할 원통을 만듭니다.
def cylinder(name, position, radius, depth, material, parent, vertices=20):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth)
    return finish(bpy.context.object, name, position, material, parent, min(0.018, depth * 0.12))


# 두 Unity 기준점을 잇는 배관·지지봉을 원통으로 배치합니다.
def strut(name, start, end, radius, material, parent, vertices=16):
    delta = xyz(end) - xyz(start)
    center = tuple((a + b) * 0.5 for a, b in zip(start, end))
    obj = cylinder(name, center, radius, delta.length, material, parent, vertices)
    obj.rotation_euler = delta.to_track_quat("Z", "Y").to_euler()
    return obj


# 바닥 회로의 환형 테두리에 사용할 저비용 토러스를 만듭니다.
def torus(name, position, radius, thickness, material, parent):
    bpy.ops.mesh.primitive_torus_add(
        major_segments=24,
        minor_segments=6,
        major_radius=radius,
        minor_radius=thickness,
    )
    obj = finish(bpy.context.object, name, position, material, parent)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


# 방 벽을 큰 설비 면으로 읽히게 하는 유지보수 패널을 제작합니다.
def build_wall_service_panel():
    root = empty("WallServicePanel")
    box("Armor_Backplate", (0, 1.35, 0.08), (2.34, 2.34, 0.14), "M4_Armor", root, 0.055)
    box("Rubber_Recess", (0, 1.35, 0.17), (1.88, 1.80, 0.07), "M4_Rubber", root, 0.025)
    for x in (-1.04, 1.04):
        box("Titanium_SideRail", (x, 1.35, 0.20), (0.12, 2.03, 0.11), "M4_Titanium", root)
    for y in (0.34, 2.36):
        box("Titanium_CrossRail", (0, y, 0.20), (2.18, 0.12, 0.11), "M4_Titanium", root)
    box("Service_Header", (-0.45, 1.93, 0.23), (0.72, 0.24, 0.06), "M4_Ceramic", root, 0.012)
    for index, y in enumerate((0.82, 1.15, 1.48)):
        box("Signal_Bus_%02d" % index, (0.28, y, 0.225), (1.18, 0.055, 0.045), "M4_Emit_Cyan", root, 0.006)
    for x in (-0.77, 0.77):
        for y in (0.58, 2.12):
            cylinder("Panel_Fastener", (x, y, 0.255), 0.045, 0.03, "M4_Brass", root, 10)
    return root


# 개별 실시간 Light 없이 발광 면과 하우징으로 벽 조명 모듈을 제작합니다.
def build_wall_light():
    root = empty("WallLight")
    box("Light_Back", (0, 2.35, 0.09), (1.94, 0.42, 0.16), "M4_Armor", root, 0.06)
    box("Ceramic_Diffuser", (0, 2.35, 0.20), (1.50, 0.20, 0.08), "M4_Ceramic", root, 0.045)
    box("Signal_Light", (0, 2.35, 0.252), (1.24, 0.10, 0.035), "M4_Emit_White", root, 0.018)
    for x in (-0.84, 0.84):
        box("Light_Bracket", (x, 2.15, 0.10), (0.14, 0.48, 0.18), "M4_Titanium", root, 0.025)
    return root


# 서로 다른 재질과 굵기의 3연 배관 및 고정 브래킷을 제작합니다.
def build_pipe_rack():
    root = empty("PipeRack")
    box("Rack_Backplate", (0, 1.25, 0.07), (2.42, 1.72, 0.12), "M4_Armor", root, 0.04)
    for index, (y, radius, material) in enumerate(((0.76, 0.075, "M4_Titanium"),
                                                   (1.23, 0.095, "M4_Brass"),
                                                   (1.70, 0.065, "M4_Rubber"))):
        strut("Utility_Pipe_%02d" % index, (-1.02, y, 0.19), (1.02, y, 0.19), radius, material, root)
        for x in (-0.72, 0.0, 0.72):
            box("Pipe_Clamp", (x, y, 0.255), (0.09, radius * 2.8, 0.07), "M4_Ceramic", root, 0.012)
    box("Flow_Signal", (0.62, 2.02, 0.18), (0.72, 0.08, 0.04), "M4_Emit_Cyan", root, 0.008)
    return root


# 벽 쪽에 붙어 통로를 침범하지 않는 얕은 상태 콘솔을 제작합니다.
def build_service_console():
    root = empty("ServiceConsole")
    box("Console_Foot", (0, 0.10, 0.02), (1.42, 0.20, 0.54), "M4_Armor", root, 0.055)
    box("Console_Pedestal", (0, 0.53, 0.03), (1.18, 0.70, 0.42), "M4_Titanium", root, 0.05)
    panel = box("Angled_ControlDeck", (0, 0.98, 0.18), (1.36, 0.22, 0.52), "M4_Armor", root, 0.055)
    panel.rotation_euler.x = math.radians(-18)
    screen = box("Signal_Display", (0, 1.08, 0.42), (0.94, 0.06, 0.32), "M4_Emit_Cyan", root, 0.018)
    screen.rotation_euler.x = math.radians(-18)
    for x in (-0.55, 0.55):
        box("Caution_EndCap", (x, 0.82, 0.12), (0.12, 0.34, 0.44), "M4_Caution", root, 0.025)
    return root


# 정돈된 설비 선반과 반복되는 압력 용기로 방 가장자리 밀도를 높입니다.
def build_supply_rack():
    root = empty("SupplyRack")
    for x in (-0.67, 0.67):
        box("Rack_Upright", (x, 0.72, 0.02), (0.12, 1.44, 0.42), "M4_Titanium", root, 0.025)
    for y in (0.12, 0.72, 1.32):
        box("Rack_Shelf", (0, y, 0.03), (1.46, 0.10, 0.48), "M4_Armor", root, 0.025)
    for index, x in enumerate((-0.42, 0.0, 0.42)):
        cylinder("Service_Canister_%02d" % index, (x, 0.42, 0.09), 0.13, 0.48,
                 "M4_Brass" if index == 1 else "M4_Ceramic", root, 14)
        box("Canister_Signal", (x, 0.62, 0.225), (0.10, 0.07, 0.025), "M4_Emit_Amber", root, 0.006)
    box("Rack_Label", (0, 1.46, 0.245), (0.82, 0.12, 0.025), "M4_Caution", root, 0.012)
    return root


# 플레이어 충돌을 만들지 않는 얇은 환형 전력 분배 바닥 인셋을 제작합니다.
def build_floor_circuit():
    root = empty("FloorCircuit")
    cylinder("Circuit_Recess", (0, 0.024, 0), 0.78, 0.035, "M4_Rubber", root, 12)
    torus("Circuit_Rim", (0, 0.049, 0), 0.64, 0.035, "M4_Titanium", root)
    cylinder("Signal_Hub", (0, 0.052, 0), 0.20, 0.035, "M4_Emit_Cyan", root, 12)
    for angle in (0, 90, 180, 270):
        radians = math.radians(angle)
        x = math.sin(radians) * 0.86
        z = math.cos(radians) * 0.86
        strip = box("Circuit_Trace", (x, 0.046, z), (0.12, 0.028, 0.65), "M4_Emit_Cyan", root, 0.006)
        strip.rotation_euler.z = radians
    return root


# 3m 셀 안에서 반복 방향을 바꿀 수 있는 저상 안전 표식 모듈을 제작합니다.
def build_floor_hazard():
    root = empty("FloorHazard")
    box("Inspection_Plate", (0, 0.020, 0), (1.65, 0.035, 1.65), "M4_Armor", root, 0.04)
    for index, offset in enumerate((-0.57, -0.19, 0.19, 0.57)):
        stripe = box("Caution_Stripe_%02d" % index, (offset, 0.045, 0),
                     (0.18, 0.025, 1.48), "M4_Caution", root, 0.008)
        stripe.rotation_euler.z = math.radians(23)
    for x in (-0.70, 0.70):
        for z in (-0.70, 0.70):
            cylinder("Floor_Fastener", (x, 0.055, z), 0.035, 0.025, "M4_Titanium", root, 8)
    return root


# 모델 루트와 모든 하위 피벗·메시를 재귀 순서로 수집합니다.
def descendants(root):
    return [root] + [child for direct in root.children for child in descendants(direct)]


# 한 자산 안에서 같은 재질을 쓰는 정적 부품을 병합해 외형을 유지하며 Unity Renderer 수를 줄입니다.
def consolidate_surfaces(root):
    groups = {}
    for obj in descendants(root):
        if obj.type != "MESH":
            continue
        material = obj.material_slots[0].material
        groups.setdefault(material.name, []).append(obj)
    for material_name, objects in groups.items():
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objects:
            obj.select_set(True)
        active = objects[0]
        bpy.context.view_layer.objects.active = active
        if len(objects) > 1:
            bpy.ops.object.join()
        active.name = "Surface_" + material_name


# 선택한 모델을 원점 FBX로 내보내고 Unity Models 폴더에 동일 바이트를 전달합니다.
def export_model(root):
    bpy.ops.object.select_all(action="DESELECT")
    objects = descendants(root)
    for obj in objects:
        if obj.type != "MESH":
            continue
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    consolidate_surfaces(root)
    objects = descendants(root)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = PORTABLE / (root.name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        object_types={"EMPTY", "MESH"},
        apply_unit_scale=True,
        global_scale=1.0,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_anim=False,
        add_leaf_bones=False,
        bake_space_transform=False,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        path_mode="COPY",
    )
    unity_path = UNITY_MODELS / path.name
    shutil.copy2(path, unity_path)
    meshes = [obj for obj in objects if obj.type == "MESH"]
    triangles = 0
    for obj in meshes:
        obj.data.calc_loop_triangles()
        triangles += len(obj.data.loop_triangles)
    return {
        "name": root.name,
        "file": path.name,
        "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
        "triangles": triangles,
        "meshCount": len(meshes),
        "unit": "meter",
        "materials": sorted({slot.material.name for obj in meshes for slot in obj.material_slots}),
    }


# 전체 키트를 한 화면에서 비교할 Eevee 카메라·조명·배경을 구성합니다.
def setup_gallery():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1440
    scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.world.color = (0.008, 0.014, 0.025)
    scene.view_settings.look = "AgX - Medium High Contrast"
    positions = {
        "WallServicePanel": (-4.2, 0, -2.35),
        "WallLight": (0, 0, -2.35),
        "PipeRack": (4.2, 0, -2.35),
        "ServiceConsole": (-3.8, 0, 1.0),
        "SupplyRack": (-0.9, 0, 1.0),
        "FloorCircuit": (2.2, 0, 1.2),
        "FloorHazard": (5.0, 0, 1.2),
    }
    for root in ROOTS:
        root.location = xyz(positions[root.name])
    box("Gallery_Floor", (0.5, -0.12, -0.4), (14.5, 0.22, 8.0), "M4_Armor", None, 0.0)
    box("Gallery_BackWall", (0, 1.6, -2.55), (13.4, 3.2, 0.18), "M4_Rubber", None, 0.0)
    bpy.ops.object.camera_add()
    camera = bpy.context.object
    camera.name = "QA_Camera"
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 10.6
    camera.location = xyz((0.5, 9.2, 10.5))
    target = xyz((0.5, 1.0, -0.2))
    camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = camera
    for name, position, energy, size, color in (
        ("QA_Key", (3, 8, 5), 1500, 5.5, (0.72, 0.86, 1.0)),
        ("QA_Fill", (-5, 5, 1), 950, 4.0, (0.30, 0.58, 1.0)),
        ("QA_Rim", (5, 4, -4), 1300, 3.0, (1.0, 0.48, 0.18)),
    ):
        bpy.ops.object.light_add(type="AREA", location=xyz(position))
        light = bpy.context.object
        light.name = name
        light.data.energy = energy
        light.data.shape = "DISK"
        light.data.size = size
        light.data.color = color
        light.rotation_euler = (target - light.location).to_track_quat("-Z", "Y").to_euler()


# E: 원본·임시 경계를 확인하고 FBX, manifest, 갤러리 렌더와 .blend를 재현합니다.
def main():
    if OUTPUT.drive.upper() != "E:" or os.environ.get("TEMP", "").upper() != "E:\\CODEXTEMP":
        raise RuntimeError("M8 authoring output and temporary files must remain on E:")
    PORTABLE.mkdir(parents=True, exist_ok=True)
    PREVIEWS.mkdir(parents=True, exist_ok=True)
    UNITY_MODELS.mkdir(parents=True, exist_ok=True)
    bpy.context.preferences.filepaths.temporary_directory = "E:/CodexTemp"
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0
    make_materials()
    for builder in (
        build_wall_service_panel,
        build_wall_light,
        build_pipe_rack,
        build_service_console,
        build_supply_rack,
        build_floor_circuit,
        build_floor_hazard,
    ):
        ROOTS.append(builder())
    bpy.context.view_layer.update()
    entries = [export_model(root) for root in ROOTS]
    manifest = {
        "schemaVersion": 1,
        "collection": "ECHO VAULT M8 Environment Kit",
        "blender": bpy.app.version_string,
        "source": "../EnvironmentKit.blend",
        "axis": "Y-up / +Z-forward in Unity",
        "assets": entries,
    }
    (PORTABLE / "manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    setup_gallery()
    if "--skip-renders" not in sys.argv:
        bpy.context.scene.render.filepath = str(PREVIEWS / "M8_EnvironmentKit.png")
        bpy.ops.render.render(write_still=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT / "EnvironmentKit.blend"))
    print("ECHO_VAULT_M8_AUTHORING_COMPLETE " + json.dumps(entries))


if __name__ == "__main__":
    main()
