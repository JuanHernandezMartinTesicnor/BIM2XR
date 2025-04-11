#pragma once

#include "Eigen/Core"
#include "triangle.h"
#include "embree4/rtcore.h"
#include "mesh.h"

#define EPSILON 1e-5

struct Ray
{
	Eigen::Vector3f origin;
	Eigen::Vector3f dir;

	Ray(Eigen::Vector3f o, Eigen::Vector3f d)
	{
		origin = o;
		dir = d;
	}
};

struct Intersection
{
	bool hit;
	Eigen::Vector3f point;
	Eigen::Vector3f normal;
	float dist;
	int primID;

	Intersection()
	{
		hit = false;
		point = Eigen::Vector3f(INFINITY, INFINITY, INFINITY);
		normal = Eigen::Vector3f(0.0f, 0.0f, 0.0f);
		dist = INFINITY;
		primID = -1;
	}

	bool operator==(const Intersection& inters)
	{
		return (hit == inters.hit && point == inters.point && dist == inters.dist);
	}

	Intersection& operator=(const Intersection& inters)
	{
		hit = inters.hit;
		point = inters.point;
		normal = inters.normal;
		dist = inters.dist;
		primID = inters.primID;

		return *this;
	}
};

class Raytracer
{
public:
	Raytracer();
	~Raytracer();

	// Load data (mesh or triangles)
	// Ray intersect with scene (pass a ray and an intersect as reference)
	void LoadData(Geometry::Mesh& mesh);	// May be better to create a mesh abstraction and use it here (and the rest of the project)
	void RayIntersect(Ray& ray, Intersection& query);

private:
	RTCDevice m_Device;
	RTCScene m_Scene;

	// Vertex Buffer	(one or more or maybe there's no need to store them)
	// Index Buffer		(one or more or maybe there's no need to store them)
};