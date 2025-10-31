cmake_minimum_required(VERSION 3.10)
project(Open3DReduced)

# Añade todos los .cpp si los hay (ajusta rutas si es necesario)
file(GLOB_RECURSE OPEN3D_REDUCED_SRC
    "${CMAKE_CURRENT_SOURCE_DIR}/*.cpp"
)

add_library(open3d_reduced STATIC ${OPEN3D_REDUCED_SRC})

target_include_directories(open3d_reduced PUBLIC
    ${CMAKE_CURRENT_SOURCE_DIR}
)

# Si necesitas enlazar Eigen o QHull:
target_link_libraries(open3d_reduced
    PUBLIC
        Eigen3::Eigen
        qhullstatic_r
)