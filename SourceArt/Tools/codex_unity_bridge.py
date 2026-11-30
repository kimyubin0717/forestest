bl_info = {
    'name': 'Codex Unity Auto Export', 'author': 'Local Codex setup',
    'version': (1, 0, 0), 'blender': (4, 0, 0),
    'category': 'Import-Export', 'location': 'View3D > Sidebar > Codex Unity',
}
import bpy
import json
import re
import time
import traceback
from pathlib import Path
from bpy.app.handlers import persistent

CONFIG = Path('C:/Users/pkt10/Documents/Codex3D/bridge.json')
_dirty = False
_last_change = 0.0
_exporting = False
_status = 'Ready. Add models to CodexExport child collections.'
_last_error = None

def settings():
    return json.loads(CONFIG.read_text(encoding='utf-8'))

def ensure_collection(name='GeneratedModel'):
    root = bpy.data.collections.get('CodexExport')
    if root is None:
        root = bpy.data.collections.new('CodexExport')
    if root.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(root)
    collection = root.children.get(name)
    if collection is None:
        collection = bpy.data.collections.new(name)
        root.children.link(collection)
    return collection

def jobs():
    root = bpy.data.collections.get('CodexExport')
    if root is None or root.name not in bpy.context.scene.collection.children:
        return []
    result = [(child.name, list(child.all_objects)) for child in root.children]
    if root.objects:
        result.append(('GeneratedModel', list(root.objects)))
    return result

def export_all():
    global _exporting, _dirty, _status, _last_error
    if bpy.context.mode != 'OBJECT':
        raise RuntimeError('Finish Edit/Sculpt/Pose mode before exporting.')
    config = settings()
    output = Path(config['unity_assets'])
    output.mkdir(parents=True, exist_ok=True)
    active = bpy.context.view_layer.objects.active
    _exporting = True
    paths = []
    try:
        used_names = set()
        for name, objects in jobs():
            objects = [o for o in objects if o.type in {'MESH', 'ARMATURE', 'EMPTY', 'CURVE'}]
            if not objects:
                continue
            safe = re.sub(r'[^\w.\-]', '_', name, flags=re.UNICODE).strip(' .')
            if not safe or safe.upper() in {'CON', 'PRN', 'AUX', 'NUL', *('COM'+str(i) for i in range(1, 10)), *('LPT'+str(i) for i in range(1, 10))}:
                raise ValueError('Choose another export collection name: ' + name)
            if safe.casefold() in used_names:
                raise ValueError('Export collection names map to the same filename: ' + name)
            used_names.add(safe.casefold())
            path = output / (safe + '.fbx')
            temporary = Path(config['staging']) / (safe + '.fbx')
            temporary.parent.mkdir(parents=True, exist_ok=True)
            with bpy.context.temp_override(selected_objects=objects, selected_editable_objects=objects, active_object=objects[0], object=objects[0]):
                bpy.ops.export_scene.fbx(
                    filepath=str(temporary), use_selection=True, object_types={'MESH', 'ARMATURE', 'EMPTY', 'OTHER'},
                    axis_forward='-Z', axis_up='Y', global_scale=1.0,
                    apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                    use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False,
                    path_mode='COPY', embed_textures=True,
                )
            temporary.replace(path)
            paths.append(str(path))
        _dirty = False
        _last_error = None
        _status = 'Exported {} model(s) at {}'.format(len(paths), time.strftime('%H:%M:%S'))
        Path(config['status']).write_text(json.dumps({'ok': True, 'files': paths, 'time': time.time()}, indent=2), encoding='utf-8')
        print('[Codex Unity] ' + _status)
        return paths
    finally:
        # FBX uses a context override; restore the active object as well.
        if active and active.name in bpy.context.view_layer.objects:
            bpy.context.view_layer.objects.active = active
        _exporting = False

@persistent
def on_update(scene, depsgraph):
    global _dirty, _last_change
    if _exporting or not getattr(scene, 'codex_unity_auto_export', True):
        return
    if not bpy.data.collections.get('CodexExport'):
        return
    if any(u.is_updated_geometry or u.is_updated_transform or isinstance(u.id, (bpy.types.Material, bpy.types.Collection)) for u in depsgraph.updates):
        _dirty = True
        _last_change = time.monotonic()

def tick():
    global _status, _last_error, _dirty
    if _dirty and time.monotonic() - _last_change > 1.5 and bpy.context.mode == 'OBJECT' and not getattr(bpy.context.screen, 'is_animation_playing', False):
        try:
            export_all()
        except Exception as exc:
            _dirty = False
            _status = 'Export failed: ' + str(exc)
            if _status != _last_error:
                traceback.print_exc()
                _last_error = _status
            Path(settings()['status']).write_text(json.dumps({'ok': False, 'error': str(exc)}), encoding='utf-8')
    return 1.0

class CODEXUNITY_OT_export(bpy.types.Operator):
    bl_idname = 'codex_unity.export_now'
    bl_label = 'Export to Unity Now'
    def execute(self, context):
        try:
            paths = export_all()
            self.report({'INFO'}, 'Exported {} model(s)'.format(len(paths)))
            return {'FINISHED'}
        except Exception as exc:
            self.report({'ERROR'}, str(exc))
            return {'CANCELLED'}

class CODEXUNITY_PT_panel(bpy.types.Panel):
    bl_label = 'Codex to Unity'
    bl_idname = 'CODEXUNITY_PT_panel'
    bl_space_type = 'VIEW_3D'
    bl_region_type = 'UI'
    bl_category = 'Codex Unity'
    def draw(self, context):
        self.layout.prop(context.scene, 'codex_unity_auto_export')
        self.layout.operator('codex_unity.export_now')
        self.layout.label(text='Collection: CodexExport')
        self.layout.label(text=_status[:65])

def register():
    bpy.types.Scene.codex_unity_auto_export = bpy.props.BoolProperty(name='Auto Export to Unity', default=True)
    bpy.utils.register_class(CODEXUNITY_OT_export)
    bpy.utils.register_class(CODEXUNITY_PT_panel)
    if on_update not in bpy.app.handlers.depsgraph_update_post:
        bpy.app.handlers.depsgraph_update_post.append(on_update)
    if not bpy.app.timers.is_registered(tick):
        bpy.app.timers.register(tick, first_interval=2.0, persistent=True)

def unregister():
    if bpy.app.timers.is_registered(tick):
        bpy.app.timers.unregister(tick)
    if on_update in bpy.app.handlers.depsgraph_update_post:
        bpy.app.handlers.depsgraph_update_post.remove(on_update)
    bpy.utils.unregister_class(CODEXUNITY_PT_panel)
    bpy.utils.unregister_class(CODEXUNITY_OT_export)
    del bpy.types.Scene.codex_unity_auto_export
