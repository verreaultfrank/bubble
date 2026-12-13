// Written by tools/blender/grass_kit.py (Ticket #128). Do not edit: change PATCH_KINDS or PATCH_SEED and rerun.
// The Grass patch layout: soft lobes on the unit sphere, in object space (Unity axes).
// Each lobe: xyz = direction, w = 2 / chord radius^2, the falloff constant. Weights follow.
#ifndef BUBBLING_GRASS_PATCHES_INCLUDED
#define BUBBLING_GRASS_PATCHES_INCLUDED

#define GRASS_PATCH_LOBES 52

static const float4 GrassPatchLobes[GRASS_PATCH_LOBES] =
{
    float4(+0.41788, +0.50938, -0.75227, 3.7965), // 42.6 deg
    float4(+0.10403, +0.02203, -0.99433, 11.9297), // 23.6 deg
    float4(+0.17755, +0.92865, -0.32569, 15.0820), // 21.0 deg
    float4(+0.83793, +0.32309, -0.43987, 5.9787), // 33.6 deg
    float4(-0.07209, -0.95247, +0.29598, 4.7911), // 37.7 deg
    float4(-0.40946, -0.90902, -0.07761, 17.3170), // 19.6 deg
    float4(-0.37642, -0.69625, +0.61118, 20.8041), // 17.8 deg
    float4(-0.44450, +0.24574, +0.86142, 4.6951), // 38.1 deg
    float4(-0.58324, -0.20881, +0.78500, 9.1864), // 27.0 deg
    float4(-0.49094, -0.24119, +0.83714, 7.4162), // 30.1 deg
    float4(+0.13481, -0.69832, -0.70298, 5.2382), // 36.0 deg
    float4(-0.36180, -0.77200, -0.52260, 13.2303), // 22.4 deg
    float4(+0.07919, +0.96994, +0.23009, 3.7930), // 42.6 deg
    float4(-0.22809, +0.97201, -0.05641, 6.3726), // 32.5 deg
    float4(+0.17651, +0.96456, -0.19613, 17.4471), // 19.5 deg
    float4(+0.97549, -0.18685, +0.11620, 4.0892), // 40.9 deg
    float4(+0.78868, +0.04766, +0.61295, 10.6406), // 25.0 deg
    float4(+0.83435, -0.43900, -0.33339, 10.9654), // 24.7 deg
    float4(+0.63563, -0.77072, -0.04436, 13.3788), // 22.3 deg
    float4(+0.84247, -0.52338, +0.12773, 37.6548), // 13.2 deg
    float4(+0.32322, -0.94585, +0.02983, 24.1522), // 16.5 deg
    float4(-0.79035, +0.60089, -0.11952, 10.6211), // 25.1 deg
    float4(-0.84075, +0.40833, -0.35554, 17.5006), // 19.5 deg
    float4(-0.58269, +0.80989, -0.06751, 19.8839), // 18.2 deg
    float4(+0.68678, +0.63432, +0.35491, 12.5076), // 23.1 deg
    float4(+0.45572, +0.71587, +0.52901, 31.4537), // 14.5 deg
    float4(+0.79532, +0.44794, +0.40842, 27.5123), // 15.5 deg
    float4(+0.58634, -0.22072, +0.77941, 14.6212), // 21.3 deg
    float4(+0.63056, -0.00182, +0.77614, 43.6064), // 12.3 deg
    float4(+0.67812, +0.04589, +0.73351, 42.0016), // 12.5 deg
    float4(-0.36937, +0.81604, -0.44457, 17.6670), // 19.4 deg
    float4(-0.16144, +0.92379, -0.34720, 48.7917), // 11.6 deg
    float4(-0.54167, +0.78003, -0.31328, 63.2822), // 10.2 deg
    float4(-0.71459, -0.69221, -0.10103, 11.3571), // 24.2 deg
    float4(-0.38777, -0.90214, -0.18917, 19.4476), // 18.5 deg
    float4(-0.96382, +0.10407, -0.24539, 11.0333), // 24.6 deg
    float4(-0.87636, +0.39366, -0.27754, 17.5112), // 19.5 deg
    float4(-0.66919, -0.09491, -0.73700, 10.3688), // 25.4 deg
    float4(-0.42304, -0.10643, -0.89984, 43.0865), // 12.4 deg
    float4(+0.79221, -0.06213, -0.60708, 101.2091), //  8.1 deg
    float4(-0.93264, -0.31496, -0.17602, 50.7303), // 11.4 deg
    float4(-0.94695, -0.31929, -0.03669, 132.1361), //  7.1 deg
    float4(-0.72696, -0.46848, -0.50205, 74.9685), //  9.4 deg
    float4(-0.62923, -0.53114, -0.56741, 188.3400), //  5.9 deg
    float4(+0.55381, +0.32426, +0.76691, 68.9233), //  9.8 deg
    float4(+0.62285, +0.34938, +0.70000, 268.6088), //  4.9 deg
    float4(+0.16667, +0.07137, -0.98343, 75.4576), //  9.3 deg
    float4(+0.80445, -0.38600, -0.45151, 83.6955), //  8.9 deg
    float4(+0.83779, -0.27727, -0.47034, 298.2943), //  4.7 deg
    float4(-0.30117, -0.14475, -0.94252, 53.4102), // 11.1 deg
    float4(-0.67690, -0.37690, +0.63226, 80.0919), //  9.1 deg
    float4(-0.68482, -0.49217, +0.53739, 256.5691), //  5.1 deg
};

static const float GrassPatchWeights[GRASS_PATCH_LOBES] =
{
    1.000, 0.952, 0.982, 0.894, 1.000, 0.913, 0.953, 1.000, 0.906, 0.957, 1.000, 0.852, 1.000, 0.956, 0.833, 1.000, 0.997, 0.954, 1.000, 0.860, 0.902, 1.000, 0.974, 0.996, 1.000, 0.911, 0.887, 1.000, 0.911, 0.804, 1.000, 0.826, 0.831, 1.000, 0.933, 1.000, 0.878, 1.000, 0.838, 1.000, 1.000, 0.958, 1.000, 0.998, 1.000, 0.843, 1.000, 1.000, 0.942, 1.000, 1.000, 0.981
};

// The summed field at a unit direction: 0 on bare ground, 0.5 at a patch edge, about 1 or more inside.
// Edges wobble a little, so patches never read as circles.
float GrassPatchField(float3 direction)
{
    float field = 0.0;
    [unroll]
    for (int i = 0; i < GRASS_PATCH_LOBES; i++)
    {
        // |d - c|^2 = 2 - 2 d.c, over the lobe's chord radius squared
        float q = (1.0 - dot(direction, GrassPatchLobes[i].xyz)) * GrassPatchLobes[i].w;
        float falloff = saturate(1.0 - q);
        field += GrassPatchWeights[i] * falloff * falloff;
    }

    float wobble = sin(dot(direction, float3(23.0, 17.0, -19.0))) * sin(dot(direction, float3(-13.0, 29.0, 11.0)))
                 + 0.5 * sin(dot(direction, float3(41.0, -37.0, 31.0)));
    return field + 0.07 * wobble;
}

#endif
