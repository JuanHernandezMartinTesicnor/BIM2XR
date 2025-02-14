
/*
* Open3D.h has been modified to add a "no graphics" mode. 
* Define OPEN3D_NO_GRAPHICS to avoid including OpenGL dependencies.
* OPEN3D_NO_GRAPHICS is defined in the properties menu for "RoomDivision" solution.
*/

#include <iostream>
#include <filesystem>
#include <regex>

#include "mesh_Open3D.h"
#include "pcd_Open3D.h"
#include "room-division.h"

int main(int argc, char* argv[])
{
	std::string exportPath;

	// Control input arguments
	if (argc < 2 || argc > 3)
	{
		std::cerr << "ERROR: Incorrect arguments\n";
		std::cerr << "Usage: ";
		std::cerr << "RoomDivision.exe Arg1 Arg2\n";
		std::cerr << "\tArg1: Path to mesh file\n";
		std::cerr << "\tArg2: (Optional) Path to save directory\n";

		return -1;
	}
	else if (argc == 3)
	{
		exportPath = std::string(argv[2]);
	}
	else
	{
		if (std::string(argv[1]) == "-h" || std::string(argv[1]) == "--help")
		{
			std::cout << "Usage: ";
			std::cout << "RoomDivision.exe Arg1 Arg2\n";
			std::cout << "\tArg1: Path to mesh file\n";
			std::cout << "\tArg2: (Optional) Path to save directory\n";
			return 0;
		}
		else
		{
			std::string filename = std::filesystem::path(std::string(argv[1])).filename().string();

			exportPath = "./" + filename.substr(0, filename.find(".")) + "/";
		}
	}

	// Create export directory if it doesn't already exist
	std::filesystem::create_directories(exportPath);
	
	// Load mesh
	Geometry::Mesh bimMesh = Geometry::MeshOpen3D(std::string(argv[1]));

	// Embree optimizacion. Improves handling of denormalized doubleing point numbers (https://github.com/embree/embree-benchmark/blob/master/code/README.md)
	//  Call at the beginning of the application main thread (before creating any embree object)
	_MM_SET_FLUSH_ZERO_MODE(_MM_FLUSH_ZERO_ON);
	_MM_SET_DENORMALS_ZERO_MODE(_MM_DENORMALS_ZERO_ON);

	// Compute point clouds
	std::vector<std::shared_ptr<Geometry::PCD>> pcds = RoomDivision(bimMesh, 2.0f, 1000);

	// Export point clouds
	std::cout << "Exporting point clouds...\n";
	for (int i = 0; i < pcds.size(); i++)
	{
		std::stringstream ss;
		ss << exportPath << "Room_" << i << ".ply";
		std::string filename = ss.str();
		std::cout << filename << "\n";

		std::shared_ptr<Geometry::PCDOpen3D> pcd = std::static_pointer_cast<Geometry::PCDOpen3D>(pcds[i]);
		pcd->Export(filename);
	}
	std::cout << "Done exporting point clouds.\n";

	return 0;
}