#include "pch.h"

#include "log.h"

#define DEBUG_LOG 1

std::mutex logMutex;

std::wstring GetTimestamp()
{
    auto now = std::chrono::system_clock::now();
    std::time_t now_c = std::chrono::system_clock::to_time_t(now);
    std::tm local_tm;
    localtime_s(&local_tm, &now_c);

    std::wstringstream ss;
    ss << std::put_time(&local_tm, L"%Y-%m-%d %H:%M:%S");
    return ss.str();
}

void LogToFile(const std::wstring& message)
{
#if DEBUG_LOG
    try
    {
        std::lock_guard<std::mutex> lock(logMutex);

        auto folder = winrt::Windows::Storage::ApplicationData::Current().LocalFolder();
        auto file = folder.CreateFileAsync(L"plugin-log.txt", winrt::Windows::Storage::CreationCollisionOption::OpenIfExists).get();
        auto path = file.Path();

        std::wofstream logFile(path.c_str(), std::ios::app);
        if (logFile.is_open())
        {
            logFile << L"[" << GetTimestamp() << L"] " << message << std::endl;
            logFile.flush();
        }
    }
    catch (const std::exception& ex)
    {
        OutputDebugStringA(("LogToFile exception: " + std::string(ex.what()) + "\n").c_str());
    }
#endif
}
