#pragma once

#include <vector>
#include <limits>
#include <iostream>

#include "Eigen/Core"
#include "embree4/rtcore.h"

#include "triangle.h"
#include "mesh.h"

constexpr float EPSILON = 1e-5f;

struct Ray
{
    Eigen::Vector3f origin;
    Eigen::Vector3f dir;

    Ray(const Eigen::Vector3f& o, const Eigen::Vector3f& d)
        : origin(o), dir(d.normalized()) {
    } // Always normalized
};

struct Intersection
{
    bool hit = false;
    Eigen::Vector3f point = Eigen::Vector3f::Constant(INFINITY);
    Eigen::Vector3f normal = Eigen::Vector3f::Zero();
    float dist = INFINITY;
    int primID = -1;

    bool operator==(const Intersection& inters) const
    {
        return hit == inters.hit && point == inters.point && dist == inters.dist;
    }

    Intersection& operator=(const Intersection& inters)
    {
        if (this != &inters)
        {
            hit = inters.hit;
            point = inters.point;
            normal = inters.normal;
            dist = inters.dist;
            primID = inters.primID;
        }
        return *this;
    }
};

class Raytracer
{
public:
    Raytracer();
    ~Raytracer();

    void LoadData(const Geometry::Mesh& mesh);
    void RayIntersect(const Ray& ray, Intersection& query) const;

private:
    RTCDevice m_Device = nullptr;
    RTCScene m_Scene = nullptr;
};
