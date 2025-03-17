import bpy
import sys

def convert_fbx_to_glb(fbx_filepath, glb_filepath):
    # Limpiar la escena actual
    bpy.ops.wm.read_factory_settings(use_empty=True)

    # Importar el archivo FBX
    bpy.ops.import_scene.fbx(filepath=fbx_filepath)

    # Exportar a GLB
    bpy.ops.export_scene.gltf(filepath=glb_filepath, export_format='GLB')

if __name__ == "__main__":
    if len(sys.argv) < 5:
        print("Usage: blender -b -P convert_fbx_to_glb.py -- <fbx_filepath_1> <glb_filepath_1> <fbx_filepath_2> <glb_filepath_2>")
    else:
        fbx_filepath_1 = sys.argv[-4]
        glb_filepath_1 = sys.argv[-3]
        fbx_filepath_2 = sys.argv[-2]
        glb_filepath_2 = sys.argv[-1]
        
        # Convertir el primer archivo FBX a GLB
        convert_fbx_to_glb(fbx_filepath_1, glb_filepath_1)
        
        # Limpiar la escena para el segundo archivo
        bpy.ops.wm.read_factory_settings(use_empty=True)
        
        # Convertir el segundo archivo FBX a GLB
        convert_fbx_to_glb(fbx_filepath_2, glb_filepath_2)

