#include "raytrace.h"
#include "utils.h"

Raytracer::Raytracer()
{
    m_Device = rtcNewDevice(nullptr);
    if (!m_Device)
        std::cerr << "Failed to create a new Embree device\n";

    m_Scene = rtcNewScene(m_Device);
}

Raytracer::~Raytracer()
{
    if (m_Scene) rtcReleaseScene(m_Scene);
    if (m_Device) rtcReleaseDevice(m_Device);
}

void Raytracer::LoadData(const Geometry::Mesh& mesh)
{
    const auto& tris = mesh.GetTriangles();
    const auto& vertices = mesh.GetVertices();

    RTCGeometry geom = rtcNewGeometry(m_Device, RTC_GEOMETRY_TYPE_TRIANGLE);

    float* vb = static_cast<float*>(rtcSetNewGeometryBuffer(
        geom, RTC_BUFFER_TYPE_VERTEX, 0, RTC_FORMAT_FLOAT3,
        3 * sizeof(float), vertices.size()));

    for (size_t i = 0; i < vertices.size(); ++i)
    {
        vb[3 * i + 0] = vertices[i].x();
        vb[3 * i + 1] = vertices[i].y();
        vb[3 * i + 2] = vertices[i].z();
    }

    uint32_t* ib = static_cast<uint32_t*>(rtcSetNewGeometryBuffer(
        geom, RTC_BUFFER_TYPE_INDEX, 0, RTC_FORMAT_UINT3,
        3 * sizeof(uint32_t), tris.size()));

    for (size_t i = 0; i < tris.size(); ++i)
    {
        ib[3 * i + 0] = tris[i][0];
        ib[3 * i + 1] = tris[i][1];
        ib[3 * i + 2] = tris[i][2];
    }

    rtcCommitGeometry(geom);
    rtcAttachGeometry(m_Scene, geom);
    rtcReleaseGeometry(geom);
    rtcCommitScene(m_Scene);
}

void Raytracer::RayIntersect(const Ray& ray, Intersection& query) const
{
    RTCRayHit rayHit = {};
    rayHit.ray.org_x = ray.origin.x();
    rayHit.ray.org_y = ray.origin.y();
    rayHit.ray.org_z = ray.origin.z();
    rayHit.ray.dir_x = ray.dir.x();
    rayHit.ray.dir_y = ray.dir.y();
    rayHit.ray.dir_z = ray.dir.z();
    rayHit.ray.tnear = 0.0f;
    rayHit.ray.tfar = std::numeric_limits<float>::infinity();
    rayHit.ray.mask = -1;
    rayHit.ray.flags = 0;
    rayHit.hit.geomID = RTC_INVALID_GEOMETRY_ID;

    // Init intersection struct
    RTCIntersectArguments args;
    rtcInitIntersectArguments(&args);

    rtcIntersect1(m_Scene, &rayHit, &args);
    
    if (rayHit.hit.geomID != RTC_INVALID_GEOMETRY_ID)
    {
        query.hit = true;
        query.dist = rayHit.ray.tfar;
        query.point = ray.origin + query.dist * ray.dir;
        query.normal = Eigen::Vector3f(rayHit.hit.Ng_x, rayHit.hit.Ng_y, rayHit.hit.Ng_z).normalized();

        // Reorient normal to point against the direction of the ray
        if (query.normal.dot(ray.dir) > 0.0f)
            query.normal = -query.normal;

        query.primID = rayHit.hit.primID;
    }
}

