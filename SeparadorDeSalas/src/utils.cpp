#include "utils.h"

#include "raytrace.h"

#include <queue>
#include <fstream>
#include <stdlib.h>
#include <time.h>

Eigen::Vector3f ProjectPoint(Eigen::Vector3f iPoint, Eigen::Vector3f pPoint, Eigen::Vector3f pDirection)
{
	float pDirectionNorm = pDirection.norm();
	return iPoint - pDirection.dot((iPoint - pDirection) / (pDirectionNorm * pDirectionNorm)) * pDirection;
}

inline bool PointLiesInPlane(Eigen::Vector3f point, Eigen::Vector3f planePoint, Eigen::Vector3f axis, float error)
{
	return PointDistanceDirAbs(point, planePoint, axis) <= error;
}

float PointDistanceDirAbs(Eigen::Vector3f point1, Eigen::Vector3f point2, Eigen::Vector3f direction)
{
	Eigen::Vector3f v12 = point2 - point1;
	float dirNorm = direction.norm();

	return ((v12.dot(direction) / (dirNorm * dirNorm)) * direction).norm();
}

inline float PointDistanceSqr(Eigen::Vector3f point1, Eigen::Vector3f point2)
{
	return ((point1 - point2).cwiseProduct(point1 - point2)).sum();
}

float PointDistance(Eigen::Vector3f point1, Eigen::Vector3f point2)
{
	return pow(PointDistanceSqr(point1, point2), 0.5f);
}

std::vector<uint32_t> ShortestCycle(uint32_t start, std::vector<std::unordered_set<uint32_t>> adjList)
{
	std::queue<std::vector<uint32_t>> queue;
	std::queue<std::vector<uint32_t>> parent;
	std::unordered_set<uint32_t> visited;

	queue.push(std::vector<uint32_t>(1,*(adjList[start].begin())));
	parent.push(std::vector<uint32_t>(1, start));

	while (!queue.empty())
	{
		std::vector<uint32_t> path = queue.front();
		queue.pop();
		uint32_t node = *(--path.end());
		std::vector<uint32_t> pathParent = parent.front();
		parent.pop();
		uint32_t nodeParent = *(--pathParent.end());

		if (visited.find(node) == visited.end())
		{
			for (const auto& neighbour : adjList[node])
			{
				// Avoid coming back to the parent node
				if (neighbour != nodeParent)
				{
					std::vector<uint32_t> newPath(path);
					newPath.push_back(neighbour);
					queue.push(newPath);

					std::vector<uint32_t> newPathParent(pathParent);
					newPathParent.push_back(node);
					parent.push(newPathParent);

					if (neighbour == start)
						return newPath;
				}
			}

			visited.insert(node);
		}
	}

	return std::vector<uint32_t>();
}

Eigen::Vector3f RandomColor()
{
	return Eigen::Vector3f((float)rand() * fInvRandMax, (float)rand() * fInvRandMax, (float)rand() * fInvRandMax);
}

char* LoadStringFromFile(const char* fileName, uint32_t& fileLen)
{
	//Se carga el fichero
	std::ifstream file;
	file.open(fileName, std::ios::in);
	if (!file) return 0;

	//Se calcula la longitud del fichero
	file.seekg(0, std::ios::end);
	fileLen = uint32_t(file.tellg());
	file.seekg(std::ios::beg);

	//Se lee el fichero
	char* source = new char[fileLen + 1];

	int i = 0;
	while (file.good())
	{
		source[i] = char(file.get());
		if (!file.eof()) i++;
		else fileLen = i;
	}
	source[fileLen] = '\0';
	file.close();

	return source;
}
