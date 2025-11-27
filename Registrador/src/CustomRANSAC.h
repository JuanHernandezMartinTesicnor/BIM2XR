
#include "open3d/pipelines/registration/TransformationEstimation.h"
#include "open3d/pipelines/registration/Registration.h"

namespace open3d {
namespace pipelines {
namespace registration {

class TransformationEstimationPointToPointYLock : public TransformationEstimationPointToPoint {
public:

    TransformationEstimationPointToPointYLock(bool with_scaling = false) : TransformationEstimationPointToPoint(with_scaling){}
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