#ifndef PLAY_BARN_BAYER_INCLUDED
#define PLAY_BARN_BAYER_INCLUDED

float BarnBayer4x4(uint2 pixel)
{
    static const float threshold[16] = {
         0,  8,  2, 10,
        12,  4, 14,  6,
         3, 11,  1,  9,
        15,  7, 13,  5
    };
    uint index = (pixel.y & 3u) * 4u + (pixel.x & 3u);
    return (threshold[index] + 0.5) / 8.0 - 1.0;
}

#endif
