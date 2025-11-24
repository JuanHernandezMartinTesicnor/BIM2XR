#ifndef _UTILS_H_
#define _UTILS_H_

#include <iostream>

class ProgressBar
{
public:
	ProgressBar(const size_t total, const size_t bar_width = 50);
	~ProgressBar();

    void Update();

private:
    size_t m_total;
    size_t m_current;
    size_t m_bar_width;
};

#endif // !_UTILS_H_
