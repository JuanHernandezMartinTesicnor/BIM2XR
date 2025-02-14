#pragma once

#include <string>

#include "mesh.h"

namespace Geometry
{
	class MeshOpen3D : public Mesh
	{
	public:
		MeshOpen3D(const std::string& path);
		~MeshOpen3D() override = default;

	private:

	};
}