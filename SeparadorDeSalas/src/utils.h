#pragma once

#include <vector>
#include <unordered_set>

#include "Eigen/Core"
#include "glm/glm.hpp"

#define UP_VECTOR Eigen::Vector3f(0.0f, 1.0f, 0.0f)
#define FORWARD_VECTOR Eigen::Vector3f(0.0f, 0.0f, -1.0f)
#define PARALLEL_TOLERANCE 0.98f
#define PI 3.14159265359
#define PI_F 3.14159265359f

const float fInvRandMax = 1.0f / (float)RAND_MAX;

template<typename T> T CantorPairing(T a, T b)
{
    return (((a + b) * (a + b + 1)) >> 2) + b;
}

template<typename T> struct Pair
{
    T a, b;

    Pair(T a, T b)
    {
        this->a = a;
        this->b = b;
    }

    bool operator==(const Pair& other) const
    {
        return a == other.a && b == other.b;
    }
};

template<typename T> struct Triad
{
    T a, b, c;

    Triad(T a, T b, T c)
    {
        this->a = a;
        this->b = b;
        this->c = c;
    }

    bool operator==(const Triad& other) const
    {
        return a == other.a && b == other.b && c == other.c;
    }
};

template<typename T> struct std::hash<Pair<T>>
{
    T operator()(const Pair<T>& p) const noexcept
    {
        return CantorPairing<T>(p.a, p.b);
    }
};


template<typename T> struct std::hash<Triad<T>>
{
    size_t operator()(const Triad<T>& t) const noexcept
    {
        return CantorPairing<T>(t.a, CantorPairing<T>(t.b, t.c));
    }
};

// https://gist.github.com/podgorskiy/04a3cb36a27159e296599183215a71b0
// Eigen matrix to glm matrix
template<typename T, int m, int n>
inline glm::mat<m, n, float, glm::precision::highp> E2GLM(const Eigen::Matrix<T, m, n>& em)
{
    glm::mat<m, n, float, glm::precision::highp> mat;
    for (int i = 0; i < m; ++i)
    {
        for (int j = 0; j < n; ++j)
        {
            mat[j][i] = em(i, j);
        }
    }
    return mat;
}

template<typename T, int m, int n>
inline Eigen::Matrix<T, m, n> GLM2E(const glm::mat<m, n, float, glm::precision::highp>& gm)
{
    Eigen::Matrix<T, m, n> mat;
    for (int i = 0; i < m; ++i)
    {
        for (int j = 0; j < n; ++j)
        {
            mat(j, i) = gm[i][j];
        }
    }
    return mat;
}

// Eigen vector to glm vector
template<typename T, int m>
inline glm::vec<m, float, glm::precision::highp> E2GLM(const Eigen::Matrix<T, m, 1>& em)
{
    glm::vec<m, float, glm::precision::highp> v;
    for (int i = 0; i < m; ++i)
    {
        v[i] = em(i);
    }
    return v;
}

Eigen::Vector3f ProjectPoint(Eigen::Vector3f iPoint, Eigen::Vector3f pPoint, Eigen::Vector3f pDirection);
inline bool PointLiesInPlane(Eigen::Vector3f point, Eigen::Vector3f planePoint, Eigen::Vector3f axis, float error = 0.0f);
float PointDistanceDirAbs(Eigen::Vector3f point1, Eigen::Vector3f point2, Eigen::Vector3f direction);
inline float PointDistanceSqr(Eigen::Vector3f point1, Eigen::Vector3f point2);
float PointDistance(Eigen::Vector3f point1, Eigen::Vector3f point2);
std::vector<uint32_t> ShortestCycle(uint32_t start, std::vector<std::unordered_set<uint32_t>> adjList);
Eigen::Vector3f RandomColor();

char* LoadStringFromFile(const char* fileName, uint32_t& fileLen);