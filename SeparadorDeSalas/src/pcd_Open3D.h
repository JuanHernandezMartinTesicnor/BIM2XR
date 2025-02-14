#pragma once

#include "pcd.h"

namespace Geometry
{
	class PCDOpen3D : public PCD
	{
	public:
		PCDOpen3D(const std::string& path);
		~PCDOpen3D() override = default;

		void Export(std::string& filename);
	private:

	};
}