
#ifndef _H_CUSTOM_UMEYAMA
#define _H_CUSTOM_UMEYAMA

#include "Eigen/Dense"

namespace Eigen
{

    template <typename Derived, typename OtherDerived>
    typename internal::umeyama_transform_matrix_type<Derived, OtherDerived>::type
        umeyama_Y_rotation_only(const MatrixBase<Derived>& src, const MatrixBase<OtherDerived>& dst)
    {
        typedef typename internal::umeyama_transform_matrix_type<Derived, OtherDerived>::type TransformationMatrixType;
        typedef typename internal::traits<TransformationMatrixType>::Scalar Scalar;
        typedef typename NumTraits<Scalar>::Real RealScalar;

        // --- Static checks and type definitions remain the same ---
        EIGEN_STATIC_ASSERT(!NumTraits<Scalar>::IsComplex, NUMERIC_TYPE_MUST_BE_REAL)
            EIGEN_STATIC_ASSERT((internal::is_same<Scalar, typename internal::traits<OtherDerived>::Scalar>::value),
                YOU_MIXED_DIFFERENT_NUMERIC_TYPES__YOU_NEED_TO_USE_THE_CAST_METHOD_OF_MATRIXBASE_TO_CAST_NUMERIC_TYPES_EXPLICITLY)

            enum { Dimension = EIGEN_SIZE_MIN_PREFER_DYNAMIC(Derived::RowsAtCompileTime, OtherDerived::RowsAtCompileTime) };
        EIGEN_STATIC_ASSERT(Dimension == 3, "Y-axis rotation constraint only makes sense for 3D data (Dimension=3).")

            typedef Matrix<Scalar, Dimension, 1> VectorType;
        typedef Matrix<Scalar, Dimension, Dimension> MatrixType;
        typedef typename internal::plain_matrix_type_row_major<Derived>::type RowMajorMatrixType;

        const Index m = src.rows(); // dimension (m=3)
        const Index n = src.cols(); // number of measurements

        // required for demeaning ...
        const RealScalar one_over_n = RealScalar(1) / static_cast<RealScalar>(n);

        // --- 1. Compute Centroids ---
        const VectorType src_mean = src.rowwise().sum() * one_over_n;
        const VectorType dst_mean = dst.rowwise().sum() * one_over_n;

        // --- 2. Demean the points ---
        const RowMajorMatrixType src_demean = src.colwise() - src_mean;
        const RowMajorMatrixType dst_demean = dst.colwise() - dst_mean;

        // --- 3. Compute Covariance Matrix (Sigma or H) ---
        // H is used here as a 3x3 matrix in the trace maximization
        const MatrixType H = one_over_n * dst_demean * src_demean.transpose();

        // --- 4. Analytical Y-Axis Rotation Calculation ---
        // The optimal Y-rotation angle (theta) minimizes the squared error
        // which is equivalent to maximizing the trace(R * H).
        // For R_y(theta), the trace is: (H_11 + H_33)cos(theta) + (H_31 - H_13)sin(theta) + H_22
        // Maximum occurs when tan(theta) = (H_31 - H_13) / (H_11 + H_33)

        const Scalar A = H(0, 0) + H(2, 2); // H_11 + H_33
        const Scalar B = H(2, 0) - H(0, 2); // H_31 - H_13

        // atan2(y, x) is used to get the angle in the correct quadrant
        const Scalar theta = std::atan2(B, A);

        // --- 5. Construct the constrained 3x3 Rotation Matrix R ---
        const Scalar cos_theta = std::cos(theta);
        const Scalar sin_theta = std::sin(theta);

        MatrixType R = MatrixType::Identity();
        R(0, 0) = cos_theta;
        R(0, 2) = sin_theta;
        R(2, 0) = -sin_theta;
        R(2, 2) = cos_theta;

        // --- 6. Construct the final 4x4 Transformation Matrix Rt ---
        TransformationMatrixType Rt = TransformationMatrixType::Identity(m + 1, m + 1);

        // Set the 3x3 rotation block (scale is c=1, so no multiplication is needed)
        Rt.block(0, 0, m, m).noalias() = R;

        // Set the translation vector t (using c=1)
        // t = dst_mean - R * src_mean
        Rt.col(m).head(m) = dst_mean;
        Rt.col(m).head(m).noalias() -= R * src_mean;

        return Rt;
    }

}

#endif // !_H_CUSTOM_UMEYAMA