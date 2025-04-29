#ifndef _BOUNDING_BOX_H_
#define _BOUNDING_BOX_H_

#include <vector>
#include <iostream>

#include "Eigen/Core"

class BoundingBox
{
public:
	BoundingBox();
	BoundingBox(Eigen::Vector3f minC, Eigen::Vector3f maxC);
	~BoundingBox() = default;

	void AddPoint(const Eigen::Vector3f& point);
	inline bool Contains(const Eigen::Vector3f& point) const;
	std::vector<BoundingBox> Subdivide(uint32_t xDiv, uint32_t yDiv, uint32_t zDiv) const;
	std::string ToString();

	inline const Eigen::Vector3f& GetMinCoord() const { return minCoord; }
	inline const Eigen::Vector3f& GetMaxCoord() const { return maxCoord; }
	inline Eigen::Vector3f GetExtent() const { return maxCoord - minCoord; }
	inline const uint32_t GetXLength() const { return maxCoord.x() - minCoord.x(); }
	inline const uint32_t GetYLength() const { return maxCoord.y() - minCoord.y(); }
	inline const uint32_t GetZLength() const { return maxCoord.z() - minCoord.z(); }

private:
	Eigen::Vector3f minCoord;
	Eigen::Vector3f maxCoord;

};

BoundingBox::BoundingBox()
{
	minCoord = Eigen::Vector3f(INFINITY, INFINITY, INFINITY);
	maxCoord = -minCoord;
}

BoundingBox::BoundingBox(Eigen::Vector3f minC, Eigen::Vector3f maxC)
{
	minCoord = minC;
	maxCoord = maxC;
}

void BoundingBox::AddPoint(const Eigen::Vector3f& point)
{
	if (point.x() < minCoord.x())		minCoord.x() = point.x();
	else if (point.x() > maxCoord.x())	maxCoord.x() = point.x();

	if (point.y() < minCoord.y())		minCoord.y() = point.y();
	else if (point.y() > maxCoord.y())	maxCoord.y() = point.y();

	if (point.z() < minCoord.z())		minCoord.z() = point.z();
	else if (point.z() > maxCoord.z())	maxCoord.z() = point.z();
}

inline bool BoundingBox::Contains(const Eigen::Vector3f& point) const
{
	return	(minCoord.x() <= point.x() && point.x() <= maxCoord.x()) &&
			(minCoord.y() <= point.y() && point.y() <= maxCoord.y()) &&
			(minCoord.z() <= point.z() && point.z() <= maxCoord.z());
}

std::vector<BoundingBox> BoundingBox::Subdivide(uint32_t xDiv, uint32_t yDiv, uint32_t zDiv) const
{
	// Check divisions size
	xDiv = std::max(1u, xDiv);
	yDiv = std::max(1u, yDiv);
	zDiv = std::max(1u, zDiv);

	std::vector<BoundingBox> bbs;
	bbs.reserve(xDiv * yDiv * zDiv);

	float xStep = (maxCoord.x() - minCoord.x()) / (float)xDiv;
	float yStep = (maxCoord.y() - minCoord.y()) / (float)yDiv;
	float zStep = (maxCoord.z() - minCoord.z()) / (float)zDiv;

	Eigen::Vector3f minC = Eigen::Vector3f().Zero();
	Eigen::Vector3f maxC = Eigen::Vector3f().Zero();
	Eigen::Vector3f step = Eigen::Vector3f(xStep, yStep, zStep);

	for (int x = 0; x < xDiv; x++)
	{
		minC.x() = minCoord.x() + (float)x * xStep;
		for (int y = 0; y < yDiv; y++)
		{
			minC.y() = minCoord.y() + (float)y * yStep;
			for (int z = 0; z < zDiv; z++) 
			{
				minC.z() = minCoord.z() + (float)z * zStep;
				maxC = minC + step;

				bbs.push_back(BoundingBox(minC, maxC));
			}
		}
	}

	return bbs;
}

std::string BoundingBox::ToString()
{
	std::stringstream ss;

	ss << "Bounding Box\n";
	ss << " - Min coord: (" << minCoord[0] << ", " << minCoord[1] << ", " << minCoord[2] << ")\n";
	ss << " - Max coord: (" << maxCoord[0] << ", " << maxCoord[1] << ", " << maxCoord[2] << ")\n\n";

	return ss.str();
}

#endif // !_BOUNDING_BOX_H_