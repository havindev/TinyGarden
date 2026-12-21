#import "TinyGardenFrontRegistration.h"
#import <Vision/Vision.h>
#import <QuartzCore/QuartzCore.h>
#include <cmath>

static constexpr float TagSide = .08f;

static simd_float3x3 SquareProjection(const simd_float2 p[4]) {
    simd_float2 a = p[1] - p[3], b = p[2] - p[3], c = p[0] - p[1] - p[2] + p[3];
    float det = a.x * b.y - b.x * a.y;
    if (fabsf(det) < 1e-5f)
        return {};
    float projectX = (c.x * b.y - b.x * c.y) / det;
    float projectZ = (a.x * c.y - c.x * a.y) / det;
    return (simd_float3x3){{
        {p[1].x * (1 + projectX) - p[0].x, p[1].y * (1 + projectX) - p[0].y, projectX},
        {p[2].x * (1 + projectZ) - p[0].x, p[2].y * (1 + projectZ) - p[0].y, projectZ},
        {p[0].x, p[0].y, 1}
    }};
}

// Use the three finder patterns to keep the tag axes consistent under camera roll.
// Vision can return an image-relative quadrilateral.
static float Luma(CVPixelBufferRef image, simd_float3x3 warp, float u, float v) {
    simd_float3 p = simd_mul(warp, (simd_float3){u, v, 1});
    int x = floorf(p.x / p.z), y = floorf(p.y / p.z);
    if (x < 0 || y < 0 || x >= CVPixelBufferGetWidth(image) || y >= CVPixelBufferGetHeight(image))
        return 127;
    if (CVPixelBufferIsPlanar(image)) {
        const auto *bytes = (const uint8_t *)CVPixelBufferGetBaseAddressOfPlane(image, 0);
        return bytes[y * CVPixelBufferGetBytesPerRowOfPlane(image, 0) + x];
    }
    const auto *bytes = (const uint8_t *)CVPixelBufferGetBaseAddress(image);
    const auto *pixel = bytes + y * CVPixelBufferGetBytesPerRow(image) + 4 * x;
    return (pixel[0] + 2 * pixel[1] + pixel[2]) * .25f;
}

static bool OrientTag(CVPixelBufferRef image, simd_float2 points[4]) {
    auto warp = SquareProjection(points);
    if (CVPixelBufferLockBaseAddress(image, kCVPixelBufferLock_ReadOnly) != kCVReturnSuccess)
        return false;
    const simd_float2 directions[] = {{1,0}, {0,1}, {-1,0}, {0,-1}};
    const int cycle[] = {0, 1, 3, 2};
    int missing = -1;
    int found = 0;
    for (int i = 0; i < 4; ++i) {
        int corner = cycle[i];
        float u = (corner & 1) ? 17.5f / 21 : 3.5f / 21;
        float v = (corner & 2) ? 17.5f / 21 : 3.5f / 21;
        float white = 0, black = 0;
        for (auto d : directions) {
            white += Luma(image, warp, u + d.x * 2 / 21, v + d.y * 2 / 21);
            black += Luma(image, warp, u + d.x * 3 / 21, v + d.y * 3 / 21);
        }
        black = (black + Luma(image, warp, u, v)) / 5;
        if (white * .25f - black > 55)
            ++found;
        else
            missing = i;
    }
    CVPixelBufferUnlockBaseAddress(image, kCVPixelBufferLock_ReadOnly);
    if (found != 3)
        return false;
    simd_float2 ordered[4];
    for (int i = 0; i < 4; ++i)
        ordered[cycle[i]] = points[cycle[(i + missing + 3) % 4]];
    memcpy(points, ordered, sizeof(ordered));
    return true;
}

struct TagPose {
    int id;
    simd_float3 position, forward, up;
};

static bool FindTag(CVPixelBufferRef image, simd_float3x3 lens, int expected, TagPose &pose) {
    float w = CVPixelBufferGetWidth(image), h = CVPixelBufferGetHeight(image);
    if (!(lens.columns[0].x > 0 && lens.columns[1].y > 0 &&
        lens.columns[2].x > 0 && lens.columns[2].x < w &&
        lens.columns[2].y > 0 && lens.columns[2].y < h))
        return false;

    auto request = [VNDetectBarcodesRequest new];
    request.symbologies = @[VNBarcodeSymbologyQR];
    auto handler = [[VNImageRequestHandler alloc] initWithCVPixelBuffer:image options:@{}];
    if (![handler performRequests:@[request] error:nil])
        return false;
    for (VNBarcodeObservation *observation in request.results) {
        NSString *payload = observation.payloadStringValue;
        if (![payload hasPrefix:@"TG:"] || payload.length != 6)
            continue;
        int id = [[payload substringFromIndex:3] intValue];
        if (id <= 0 || (expected && id != expected) ||
            ![payload isEqualToString:[NSString stringWithFormat:@"TG:%03d", id]])
            continue;
        CGPoint corners[] = {observation.bottomLeft, observation.bottomRight, observation.topLeft, observation.topRight};
        simd_float2 points[4];
        for (int i = 0; i < 4; ++i)
            points[i] = {(float)corners[i].x * w, (1.f - (float)corners[i].y) * h};
        if (simd_distance(points[0], points[1]) < 25 || simd_distance(points[0], points[2]) < 25 ||
            !OrientTag(image, points))
            continue;
        auto projected = simd_mul(simd_inverse(lens), SquareProjection(points));
        auto x = projected.columns[0], z = projected.columns[1], t = projected.columns[2];
        float lx = simd_length(x), lz = simd_length(z);
        if (!(lx > .01f && lz > .01f && fabsf(lx / lz - 1) < .18f &&
            fabsf(simd_dot(x, z) / (lx * lz)) < .14f))
            continue;
        float scale = 2 * TagSide / (lx + lz);
        x = simd_normalize(x);
        z = simd_normalize(z - x * simd_dot(x, z));
        auto rotation = simd_transpose((simd_float3x3){{x, simd_cross(x, z), z}});
        auto position = -simd_mul(rotation, t * scale + (x + z) * (TagSide * .5f));
        if (!(position.y > .015f && simd_length(position) < 3))
            continue;
        pose = {id, position, rotation.columns[2], -rotation.columns[1]};
        return true;
    }
    return false;
}

bool TGReadRearTag(ARFrame *frame, float *data, int &id) {
    TagPose pose;
    if (!frame || frame.camera.trackingState != ARTrackingStateNormal ||
        !FindTag(frame.capturedImage, frame.camera.intrinsics, 0, pose))
        return false;

    // Convert the raw landscape sensor axes to Unity's AR session space.
    auto camera = simd_inverse([frame.camera viewMatrixForOrientation:UIInterfaceOrientationLandscapeRight]);
    auto right = simd_cross(pose.up, pose.forward);
    auto markerFromCamera = simd_float3x3{{right, pose.up, pose.forward}};
    auto cameraFromMarker = simd_transpose(markerFromCamera);
    auto p = -simd_mul(cameraFromMarker, pose.position);
    auto worldPoint = simd_mul(camera, (simd_float4){p.x, p.y, -p.z, 1});
    auto z = cameraFromMarker.columns[2], y = cameraFromMarker.columns[1];
    auto worldForward = simd_mul(camera, (simd_float4){z.x, z.y, -z.z, 0});
    auto worldUp = simd_mul(camera, (simd_float4){y.x, y.y, -y.z, 0});
    const float result[] = {worldPoint.x, worldPoint.y, -worldPoint.z,
        worldForward.x, worldForward.y, -worldForward.z, worldUp.x, worldUp.y, -worldUp.z};
    memcpy(data, result, sizeof(result));
    id = pose.id;
    return true;
}

@implementation TGFrontRegistration {
    int expectedTag;
    float result[13];
    NSTimeInterval resultAt;
}

- (void)setTag:(int)tag {
    expectedTag = tag;
    [self resetPose];
}

- (void)updateWithFrame:(CVPixelBufferRef)image intrinsics:(simd_float3x3)lens {
    double now = CACurrentMediaTime();
    if (!expectedTag)
        return;
    TagPose pose;
    bool found = FindTag(image, lens, expectedTag, pose);
    @synchronized(self) {
        if (!found) {
            resultAt = 0;
            return;
        }
        float w = CVPixelBufferGetWidth(image), h = CVPixelBufferGetHeight(image);
        auto p = pose.position, f = pose.forward, u = pose.up;
        const float values[] = {p.x, p.y, p.z, f.x, f.y, f.z, u.x, u.y, u.z,
            lens.columns[0].x / w, lens.columns[1].y / h, lens.columns[2].x / w, lens.columns[2].y / h};
        memcpy(result, values, sizeof(values));
        resultAt = now;
    }
}

- (int)readPose:(float *)pose {
    @synchronized(self) {
        if (!resultAt || CACurrentMediaTime() - resultAt > .25)
            return 0;
        memcpy(pose, result, sizeof(result));
        return 1;
    }
}

- (void)resetPose {
    @synchronized(self) {
        resultAt = 0;
    }
}
@end
