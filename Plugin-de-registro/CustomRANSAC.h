
#ifndef _H_CUSTOM_RANSAC
#define _H_CUSTOM_RANSAC

#include "open3d/pipelines/registration/TransformationEstimation.h"
#include "open3d/pipelines/registration/Registration.h"

namespace open3d {
namespace pipelines {
namespace registration {

class TransformationEstimationPointToPointYLock : TransformationEstimationPointToPoint {
public:
    Eigen::Matrix4d ComputeTransformation(
        const geometry::PointCloud& source,
        const geometry::PointCloud& target,
        const CorrespondenceSet& corres) const override;
};

RegistrationResult RegistrationRANSACBasedOnFeatureMatchingYLock(
    const geometry::PointCloud& source,
    const geometry::PointCloud& target,
    const Feature& source_features,
    const Feature& target_features,
    bool mutual_filter,
    double max_correspondence_distance,
    const TransformationEstimation& estimation =
    TransformationEstimationPointToPoint(false),
    int ransac_n = 3,
    const std::vector<std::reference_wrapper<const CorrespondenceChecker>>
    & checkers = {},
    const RANSACConvergenceCriteria& criteria =
    RANSACConvergenceCriteria());

RegistrationResult RegistrationRANSACBasedOnCorrespondenceYLock(
    const geometry::PointCloud& source,
    const geometry::PointCloud& target,
    const CorrespondenceSet& corres,
    double max_correspondence_distance,
    const TransformationEstimation& estimation =
    TransformationEstimationPointToPoint(false),
    int ransac_n = 3,
    const std::vector<std::reference_wrapper<const CorrespondenceChecker>>
    & checkers = {},
    const RANSACConvergenceCriteria& criteria =
    RANSACConvergenceCriteria());

}
}
}

#endif // !_H_CUSTOM_RANSAC