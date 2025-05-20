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
    args = sys.argv

    # Buscar el índice del "--"
    try:
        idx = args.index("--")
        conversion_args = args[idx + 1:]  # Solo los argumentos después del --
    except ValueError:
        print("Error: No se encontró '--' en los argumentos.")
        sys.exit(1)

    if len(conversion_args) % 2 != 0:
        print("Error: Debes proporcionar pares de argumentos <fbx_filepath> <glb_filepath>.")
        sys.exit(1)

    # Procesar cada par de fbx/glb
    for i in range(0, len(conversion_args), 2):
        fbx_filepath = conversion_args[i]
        glb_filepath = conversion_args[i + 1]
        convert_fbx_to_glb(fbx_filepath, glb_filepath)
