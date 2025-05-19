#pragma once

#include "BIM2XR.g.h"

namespace winrt::BIM2XRUnityPlugin::implementation
{
    struct BIM2XR : BIM2XRT<BIM2XR>
    {
        BIM2XR() = default;

        int32_t MyProperty();
        void MyProperty(int32_t value);
    };
}

namespace winrt::BIM2XRUnityPlugin::factory_implementation
{
    struct BIM2XR : BIM2XRT<BIM2XR, implementation::BIM2XR>
    {
    };
}
