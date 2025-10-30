
#include <filesystem>
#include <iostream>
#include <fstream>
#include <chrono>
#include <cxxopts.hpp>
#include <numeric>

#include "open3d/geometry/PointCloud.h"
#include "open3d/io/PointCloudIO.h"
#include "open3d/utility/Logging.h"
#include "Registration.h"
#include "util.h"

void ExportPerformanceMetrics(const size_t target_size, const size_t candidate_size, const RegistrationResult& RANSAC_res,
    const std::vector<RegistrationResult>& ICP_res, const uint32_t reg_time, const std::string file_path)
{
    std::ofstream file(file_path);

    if (!file.is_open())
    {
        std::cerr << "Error opening or creating the export csv file: " << file_path << "\n";
        return;
    }

    // Write first table with pcds info and exec time
    file << "Target points;Candidate points;Exec Time\n" << target_size << ";" << candidate_size << ";" << reg_time << "\n";

    // Add space between tables
    file << "\n\n";

    // Write second table
    std::vector<std::string> icp_modes = { "ICP(po 2.0)", "ICP(po 1.2)", "ICP(pl 2.0)", "ICP(pl 1.2)" };
    file << "Mode;Result;Fitness;RMSE;Distance\n";
    file << "RANSAC;" << RANSAC_res.result << ";" << RANSAC_res.fitness << ";" << RANSAC_res.rmse << ";" << RANSAC_res.centroid_dist << "\n";
    for (size_t i = 0; i < ICP_res.size(); i++)
    {
        file << icp_modes[i] << ";" << ICP_res[i].result << ";" << ICP_res[i].fitness << ";" << ICP_res[i].rmse << ";" << ICP_res[i].centroid_dist << "\n";
    }

    file.close();
}

void WritePLYHeader(std::ofstream& file, const size_t num_points)
{
    // Magic number
    file << "ply" << "\n";
    // Format
    file << "format ascii 1.0" << "\n";
    // Comment
    file << "comment Created in BIM2XR Unity App" << "\n";
    // Add element
    file << "element vertex " << num_points << "\n";
    // Add properties
    file << "property float x" << "\n";
    file << "property float y" << "\n";
    file << "property float z" << "\n";
    file << "property float nx" << "\n";
    file << "property float ny" << "\n";
    file << "property float nz" << "\n";
    // End header
    file << "end_header" << "\n";
}

void ExportPointcloud(const std::string file_path, const std::shared_ptr<open3d::geometry::PointCloud> pcd, const Eigen::Matrix4d transform)
{
    std::ofstream file(file_path);

    if (!file.is_open())
    {
        std::cerr << "Error opening or creating the export csv file: " << file_path << "\n";
        return;
    }

    WritePLYHeader(file, pcd->points_.size());

    auto export_pcd = pcd->Transform(transform);

    for (size_t i = 0; i < export_pcd.points_.size(); i++)
    {
        auto& points = export_pcd.points_;
        auto& normals = export_pcd.normals_;

        file << points[i][0] << " " << points[i][1] << " " << points[i][2] << " " << normals[i][0] << " " << normals[i][1] << " " << normals[i][2] << "\n";
    }

    file.close();
}

void ExportResults(const std::string filename, const std::shared_ptr<open3d::geometry::PointCloud> target,
    const std::shared_ptr<open3d::geometry::PointCloud> candidate, const Eigen::Matrix4d transform,
    const RegistrationResult& RANSAC_res, const std::vector<RegistrationResult>& ICP_res, const uint32_t reg_time)
{
    std::string csv_path = filename + ".csv";
    std::string target_path = filename + "_target.ply";
    std::string candidate_path = filename + "_candidate.ply";

    ExportPerformanceMetrics(target->points_.size(), candidate->points_.size(), RANSAC_res, ICP_res, reg_time, csv_path);
    ExportPointcloud(target_path, target, Eigen::Matrix4d::Identity());
    ExportPointcloud(candidate_path, candidate, transform);
}

int main(int argc, char* argv[]) 
{
    // Parse arguments
    cxxopts::Options options("Registrador", "Registro de nubes de puntos");

    options.add_options()
        ("t,target", "Path to target point cloud", cxxopts::value<std::string>())
        ("c,candidates", "Path to folder containing candidate point clouds", cxxopts::value<std::string>())
        ("l,lock", "Enable Y rotation lock", cxxopts::value<bool>()->default_value("false"))
        ("m,multistage", "Use multi stage RANSAC (optional)", cxxopts::value<bool>()->default_value("false"))
        ("e,edges", "Use edge extraction (optional)", cxxopts::value<bool>()->default_value("false"))
        ("x,export", "Export results and performance metrics (optional)", cxxopts::value<std::string>()->default_value("none"))
        ("h,help", "Show help");

    cxxopts::ParseResult result;

    try {

        result = options.parse(argc, argv);
    }
    catch (const cxxopts::exceptions::exception& e) {
        std::cerr << "Error parsing arguments: " << e.what() << std::endl;
        return -1;
    }

    if (result.count("help") || !result.count("target") || !result.count("candidates")) {
        std::cout << options.help() << std::endl;
        return 0;
    }


    std::string target_path = result["target"].as<std::string>();
    std::string candidates_path = result["candidates"].as<std::string>();
    bool use_multistage = result["multistage"].as<bool>();
    bool use_edges = result["edges"].as<bool>();
    bool y_lock = result["lock"].as<bool>();
    std::string export_name = result["export"].as<std::string>();
    bool export_perf = static_cast<bool>(export_name.compare("none"));

    std::cout << "\n";
    std::cout << "- Target:\t\t" << target_path << std::endl;
    std::cout << "- Candidates folder:\t" << candidates_path << std::endl;
    std::cout << "- Multistage RANSAC:\t" << (use_multistage ? "True" : "False") << std::endl;
    std::cout << "- Edge extraction:\t" << (use_edges ? "True" : "False") << std::endl;
    std::cout << "- Export results:\t" << (export_perf ? "True" : "False") << std::endl;
    std::cout << "\n";


    // Disable Open3D logs
    open3d::utility::SetVerbosityLevel(open3d::utility::VerbosityLevel::Error);

    // Read target
    std::cout << "Reading target...\n\n";
    auto target_pcd = open3d::io::CreatePointCloudFromFile(target_path);
    auto candidate_pcds = std::vector<std::shared_ptr<open3d::geometry::PointCloud>>();

    // Read all pcds in candidate folders
    std::cout << "Reading candidates...\n\n";
    for (const auto& entry : std::filesystem::directory_iterator(candidates_path)) {
        if (entry.is_regular_file()) {
            std::string file_path = entry.path().string();

            auto pcd = open3d::io::CreatePointCloudFromFile(file_path);

            candidate_pcds.push_back(pcd);
        }
    }

    std::cout << "Starting registration of " << candidate_pcds.size() << " pcds\n\n";

    // Set up registration
    std::vector<double> downsamples;
    if (use_multistage)
        downsamples = { 0.4, 0.15 };
    else
        downsamples = { 0.15 };
    Registration registration(downsamples, use_edges);
    const double voxel_size = 0.075;

    registration.SetTargetPcd(target_pcd, voxel_size);
    registration.SetCandidatePcds(candidate_pcds, voxel_size);

    // Start time measurement
    auto start = std::chrono::high_resolution_clock::now();

    // Exectute global registration --> RANSAC
    std::vector<Eigen::Matrix4d> ransac_transforms(candidate_pcds.size());
    std::vector<RegistrationResult> ransac_res = registration.RANSAC(ransac_transforms, 0.9, y_lock);

    // Create an indices vector to select the best candidates
    std::vector<size_t> candidate_indices = std::vector<size_t>(candidate_pcds.size());
    std::iota(candidate_indices.begin(), candidate_indices.end(), 0);
    const int max_candidates = candidate_pcds.size() < 5 ? static_cast<int>(candidate_pcds.size()) : 5;

    // Order the indices vector by the fitness result of each candidate
    std::stable_sort(candidate_indices.begin(), candidate_indices.end(),
        [&ransac_res](size_t i1, size_t i2) {return ransac_res[i1].result > ransac_res[i2].result; });

    // Execute ICP on the best candidates
    std::vector<RegistrationResult> icp_res(max_candidates);
    std::vector<Eigen::Matrix4d> icp_transform(max_candidates);

    std::cout << "Running ICP on best " << max_candidates << " candidates\n";
    {
        ProgressBar pb(max_candidates);
#pragma omp parallel for
        for (int i = 0; i < max_candidates; i++)
        {
            icp_transform[i] = Eigen::Matrix4d();
            icp_res[i] = registration.ICP(icp_transform[i], ransac_transforms[candidate_indices[i]], 
                static_cast<int>(candidate_indices[i]), 1.2 * voxel_size, 200, true);
            pb.Update();
        }
    }

    // Select best result
    size_t best_id = 0;
    float best_res = 0.0f;
    Eigen::Matrix4d& best_transform = icp_transform[0];

    for (size_t i = 0; i < max_candidates; i++)
    {
        if (icp_res[i].result > best_res)
        {
            best_res = icp_res[i].result;
            best_id = candidate_indices[i];
            best_transform = icp_transform[i];
        }
    }

    // End time measurement
    auto end = std::chrono::high_resolution_clock::now();
    auto duration = std::chrono::duration_cast<std::chrono::milliseconds>(end - start);

    // TEST ONLY
    std::cout << "Running ICP tests\n";
    std::vector<RegistrationResult> icp_test_res(4);
    Eigen::Matrix4d icp_test_transform;

    icp_test_res[0] = registration.ICP(icp_test_transform, ransac_transforms[best_id],
        best_id, 2.0 * voxel_size, 200, false);
    icp_test_res[1] = registration.ICP(icp_test_transform, ransac_transforms[best_id],
        best_id, 1.2 * voxel_size, 200, false);
    icp_test_res[2] = registration.ICP(icp_test_transform, ransac_transforms[best_id],
        best_id, 2.0 * voxel_size, 200, true);
    icp_test_res[3] = registration.ICP(icp_test_transform, ransac_transforms[best_id],
        best_id, 1.2 * voxel_size, 200, true);


    // Print elapsed time
    std::cout << "Registration took " << duration.count() << "ms\n\n";

    // Print ICP transform matrix
    std::cout << "Final Matrix:\n" << best_transform << "\n";

    if (export_perf)
    {
        std::stringstream ss;

        ss << "./" << export_name;

        ExportResults(ss.str(), target_pcd, candidate_pcds[best_id], best_transform, ransac_res[best_id], icp_test_res, static_cast<uint32_t>(duration.count()));
    }

    return 0;
}
