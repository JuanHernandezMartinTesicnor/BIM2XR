#include "raytrace.h"

#include "utils.h"

#include <limits>
#include <iostream>

Raytracer::Raytracer()
{
	m_Device = rtcNewDevice(NULL);
	if (m_Device == NULL)
		std::cout << "Failed to create a new Embree devide\n";
	m_Scene = rtcNewScene(m_Device);
}

Raytracer::~Raytracer()
{
	rtcReleaseScene(m_Scene);
	rtcReleaseDevice(m_Device);
}

void Raytracer::LoadData(Geometry::Mesh& mesh)
{
	std::vector<Triangle> tris = mesh.GetTriangles();
	std::vector<Eigen::Vector3f> vertices = mesh.GetVertices();
	RTCGeometry geom = rtcNewGeometry(m_Device, RTC_GEOMETRY_TYPE_TRIANGLE);
	
	float* vb = (float*)rtcSetNewGeometryBuffer(geom, RTC_BUFFER_TYPE_VERTEX, 0, RTC_FORMAT_FLOAT3, 3 * sizeof(float), vertices.size());
	for (int i = 0; i < (int)vertices.size(); i++)
	{
		vb[3 * i + 0] = (float) vertices[i][0];
		vb[3 * i + 1] = (float) vertices[i][1];
		vb[3 * i + 2] = (float) vertices[i][2];
	}

	uint32_t* ib = (uint32_t*) rtcSetNewGeometryBuffer(geom, RTC_BUFFER_TYPE_INDEX, 0, RTC_FORMAT_UINT3, 3 * sizeof(uint32_t), tris.size());
	for (int i = 0; i < tris.size(); i++)
	{
		ib[3 * i + 0] = tris[i][0];
		ib[3 * i + 1] = tris[i][1];
		ib[3 * i + 2] = tris[i][2];
	}

	rtcCommitGeometry(geom);
	uint32_t geomID = rtcAttachGeometry(m_Scene, geom);
	rtcReleaseGeometry(geom);
	rtcCommitScene(m_Scene);
}

void Raytracer::RayIntersect(Ray& ray, Intersection& query)
{
	RTCRayHit rayHit;
	rayHit.ray.org_x = (float) ray.origin.x(); rayHit.ray.org_y = (float) ray.origin.y(); rayHit.ray.org_z = (float) ray.origin.z();
	rayHit.ray.dir_x = (float) ray.dir.x(); rayHit.ray.dir_y = (float) ray.dir.y(); rayHit.ray.dir_z = (float) ray.dir.z();
	rayHit.ray.tnear = 0.0f;
	rayHit.ray.tfar = std::numeric_limits<float>::infinity();
	rayHit.ray.flags = 0;
	rayHit.ray.mask = 1;	
	rayHit.hit.geomID = RTC_INVALID_GEOMETRY_ID;
	
	RTCRayQueryContext context;
	RTCIntersectArguments intersectArgs;
	rtcInitIntersectArguments(&intersectArgs);
	intersectArgs.context = &context;
	
	rtcIntersect1(m_Scene, &rayHit, &intersectArgs);

	if (rayHit.hit.geomID != RTC_INVALID_GEOMETRY_ID)
	{
		query.dist = rayHit.ray.tfar;
		query.hit = true;
		query.point = ray.origin + query.dist * ray.dir;
		query.normal.x() = rayHit.hit.Ng_x;
		query.normal.y() = rayHit.hit.Ng_y;
		query.normal.z() = rayHit.hit.Ng_z;
		query.primID = rayHit.hit.primID;
	}
}
