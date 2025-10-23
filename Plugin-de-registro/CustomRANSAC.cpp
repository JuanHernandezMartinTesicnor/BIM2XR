
#include "pch.h"

#include "CustomRANSAC.h"

#include "open3d/geometry/KDTreeFlann.h"
#include "open3d/geometry/PointCloud.h"
#include "open3d/pipelines/registration/Feature.h"
#include "open3d/utility/Logging.h"
#include "open3d/utility/Parallel.h"
#include "open3d/utility/Random.h"

#include "custom-umeyama.h"

namespace open3d {
namespace pipelines {
namespace registration {

static RegistrationResult GetRegistrationResultAndCorrespondences(
    const geometry::PointCloud& source,
    const geometry::PointCloud& target,
    const geometry::KDTreeFlann& target_kdtree,
    double max_correspondence_distance,
    const Eigen::Matrix4d& transformation,
    double maxRotationDeg = 20.0f)
{
    RegistrationResult result(transformation);
    if (max_correspondence_distance <= 0.0) {
        return result;
    }

    double error2 = 0.0;

#pragma omp parallel
    {
        double error2_private = 0.0;
        CorrespondenceSet correspondence_set_private;
#pragma omp for nowait
        for (int i = 0; i < (int)source.points_.size(); i++) {
            std::vector<int> indices(1);
            std::vector<double> dists(1);
            const auto& point = source.points_[i];
            if (target_kdtree.SearchHybrid(point, max_correspondence_distance,
                1, indices, dists) > 0) {
                error2_private += dists[0];
                correspondence_set_private.push_back(
                    Eigen::Vector2i(i, indices[0]));
            }
        }
#pragma omp critical(GetRegistrationResultAndCorrespondences)
        {
            for (int i = 0; i < (int)correspondence_set_private.size(); i++) {
                result.correspondence_set_.push_back(
                    correspondence_set_private[i]);
            }
            error2 += error2_private;
        }
    }

    if (result.correspondence_set_.empty()) {
        result.fitness_ = 0.0;
        result.inlier_rmse_ = 0.0;
    }
    else {
        size_t corres_number = result.correspondence_set_.size();
        result.fitness_ = (double)corres_number / (double)source.points_.size();
        result.inlier_rmse_ = std::sqrt(error2 / (double)corres_number);
        /*
        // === FILTRO DE ROTACIÓN EN X Y Z ===
        // Extraemos la submatriz 3x3 de rotación
        Eigen::Matrix3d R = transformation.block<3, 3>(0, 0);
        // Obtenemos ángulos de Euler (intrínsecos XYZ), en radianes
        Eigen::Vector3d euler = R.eulerAngles(0, 1, 2);
        // Convertimos a grados y normalizamos a [-180,180)
        double rotX = euler[0] * 180.0 / M_PI;
        double rotZ = euler[2] * 180.0 / M_PI;
        if (rotX > 180.0) rotX -= 360.0;
        if (rotZ > 180.0) rotZ -= 360.0;

        // Si supera el umbral, anulamos el fitness
        if (std::abs(rotX) > maxRotationDeg ||
            std::abs(rotZ) > maxRotationDeg)
        {
            // opcionalmente: result.inlier_rmse_ = std::numeric_limits<double>::infinity();
            result.fitness_ = 0.0;
        }*/
    }
    return result;
}

static double EvaluateInlierCorrespondenceRatio(
    const geometry::PointCloud& source,
    const geometry::PointCloud& target,
    const CorrespondenceSet& corres,
    double max_correspondence_distance,
    const Eigen::Matrix4d& transformation) {
    RegistrationResult result(transformation);

    int inlier_corres = 0;
    double max_dis2 = max_correspondence_distance * max_correspondence_distance;
    for (const auto& c : corres) {
        double dis2 =
            (source.points_[c[0]] - target.points_[c[1]]).squaredNorm();
        if (dis2 < max_dis2) {
            inlier_corres++;
        }
    }

    return double(inlier_corres) / double(corres.size());
}

RegistrationResult RegistrationRANSACBasedOnFeatureMatchingYLock(
    const geometry::PointCloud& source,
    const geometry::PointCloud& target,
    const Feature& source_features,
    const Feature& target_features,
    bool mutual_filter,
    double max_correspondence_distance,
    const TransformationEstimation
    & estimation /* = TransformationEstimationPointToPoint(false)*/,
    int ransac_n /* = 3*/,
    const std::vector<std::reference_wrapper<const CorrespondenceChecker>>
    & checkers /* = {}*/,
    const RANSACConvergenceCriteria
    & criteria /* = RANSACConvergenceCriteria()*/) {
    if (ransac_n < 3 || max_correspondence_distance <= 0.0) {
        return RegistrationResult();
    }
    CorrespondenceSet corres = CorrespondencesFromFeatures(
        source_features, target_features, mutual_filter);
    return RegistrationRANSACBasedOnCorrespondenceYLock(
        source, target, corres, max_correspondence_distance, estimation,
        ransac_n, checkers, criteria);
}

RegistrationResult RegistrationRANSACBasedOnCorrespondenceYLock(
    const geometry::PointCloud& source,
    const geometry::PointCloud& target,
    const CorrespondenceSet& corres,
    double max_correspondence_distance,
    const TransformationEstimation& estimation
    /* = TransformationEstimationPointToPoint(false)*/,
    int ransac_n /* = 3*/,
    const std::vector<std::reference_wrapper<const CorrespondenceChecker>>
    & checkers /* = {}*/,
    const RANSACConvergenceCriteria& criteria
/* = RANSACConvergenceCriteria()*/) {
    if (ransac_n < 3 || (int)corres.size() < ransac_n ||
        max_correspondence_distance <= 0.0) {
        return RegistrationResult();
    }

    RegistrationResult best_result;
    geometry::KDTreeFlann kdtree(target);
    int est_k_global = criteria.max_iteration_;
    int total_validation = 0;

#pragma omp parallel
    {
        CorrespondenceSet ransac_corres(ransac_n);
        RegistrationResult best_result_local;
        int est_k_local = criteria.max_iteration_;
        utility::random::UniformIntGenerator<int> rand_gen(0,
            corres.size() - 1);

#pragma omp for nowait
        for (int itr = 0; itr < criteria.max_iteration_; itr++) {
            if (itr < est_k_global) {
                for (int j = 0; j < ransac_n; j++) {
                    ransac_corres[j] = corres[rand_gen()];
                }

                Eigen::Matrix4d transformation =
                    estimation.ComputeTransformation(source, target,
                        ransac_corres);

                // Check transformation: inexpensive
                bool check = true;
                for (const auto& checker : checkers) {
                    if (!checker.get().Check(source, target, ransac_corres,
                        transformation)) {
                        check = false;
                        break;
                    }
                }
                if (!check) continue;

                // Expensive validation
                geometry::PointCloud pcd = source;
                pcd.Transform(transformation);
                auto result = GetRegistrationResultAndCorrespondences(
                    pcd, target, kdtree, max_correspondence_distance,
                    transformation);

                if (result.IsBetterRANSACThan(best_result_local)) {
                    best_result_local = result;

                    double corres_inlier_ratio =
                        EvaluateInlierCorrespondenceRatio(
                            pcd, target, corres,
                            max_correspondence_distance,
                            transformation);

                    // Update exit condition if necessary
                    double est_k_local_d =
                        std::log(1.0 - criteria.confidence_) /
                        std::log(1.0 -
                            std::pow(corres_inlier_ratio, ransac_n));
                    // This prevents having a negative number of iterations:
                    // est_k_local_d = -inf if corres_inlier_ratio = 0.0
                    est_k_local_d =
                        est_k_local_d < 0 ? est_k_local : est_k_local_d;
                    est_k_local =
                        est_k_local_d < est_k_global
                        ? static_cast<int>(std::ceil(est_k_local_d))
                        : est_k_local;
                    utility::LogDebug(
                        "Thread {:06d}: registration fitness={:.3f}, "
                        "corres inlier ratio={:.3f}, "
                        "Est. max k = {}",
                        itr, result.fitness_, corres_inlier_ratio,
                        est_k_local_d);
                }
#pragma omp critical
                {
                    total_validation += 1;
                    if (est_k_local < est_k_global) {
                        est_k_global = est_k_local;
                    }
                }
            }  // if
        }      // for loop

#pragma omp critical(RegistrationRANSACBasedOnCorrespondence)
        {
            if (best_result_local.IsBetterRANSACThan(best_result)) {
                best_result = best_result_local;
            }
        }
    }
    utility::LogDebug(
        "RANSAC exits after {:d} validations. Best inlier ratio {:e}, "
        "RMSE {:e}",
        total_validation, best_result.fitness_, best_result.inlier_rmse_);
    return best_result;
}

Eigen::Matrix4d TransformationEstimationPointToPointYLock::ComputeTransformation(
    const geometry::PointCloud& source,
    const geometry::PointCloud& target,
    const CorrespondenceSet& corres) const {
    if (corres.empty()) return Eigen::Matrix4d::Identity();
    using Matrix3Xd = Eigen::Matrix<double, 3, Eigen::Dynamic>;
    Matrix3Xd source_mat(3, corres.size());
    Matrix3Xd target_mat(3, corres.size());
    for (size_t i = 0; i < corres.size(); i++) {
        source_mat.block<3, 1>(0, i) = source.points_[corres[i][0]];
        target_mat.block<3, 1>(0, i) = target.points_[corres[i][1]];
    }
    return Eigen::umeyama_Y_rotation_only(source_mat, target_mat);
}

}
}
}
