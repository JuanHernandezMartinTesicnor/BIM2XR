
#include "util.h"

ProgressBar::ProgressBar(const size_t total, const size_t bar_width)
    :m_total(total),
    m_current(0),
    m_bar_width(bar_width)
{
}

ProgressBar::~ProgressBar()
{
    std::cout << "\n";
}

void ProgressBar::Update()
{
#pragma omp critical
    {
        ++m_current;
        float progress = static_cast<float>(m_current) / m_total;
        int pos = static_cast<int>(m_bar_width * progress);

        std::cout << "[";
        for (size_t i = 0; i < m_bar_width; ++i) {
            if (i < pos) std::cout << "=";
            else if (i == pos) std::cout << ">";
            else std::cout << " ";
        }
        std::cout << "] " << int(progress * 100.0) << " %\r";
        std::cout.flush();
    }
}