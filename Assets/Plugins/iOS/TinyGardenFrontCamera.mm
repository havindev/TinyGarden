#import <AVFoundation/AVFoundation.h>
#import <os/lock.h>
#import "TinyGardenFrontRegistration.h"
#include <atomic>
#include <cstring>

@interface TGFrontCamera : NSObject <AVCaptureVideoDataOutputSampleBufferDelegate> {
@public
    dispatch_queue_t captureQueue;
    AVCaptureSession *session;
    dispatch_queue_t framesQueue;
    TGFrontRegistration *registration;
    int rearTag;
    float rearPose[9];
    double rearTagTime;
    bool rearScanPending;
    std::atomic<bool> wantsCapture;
    std::atomic<int> status;
    std::atomic<bool> stopping;
    os_unfair_lock frameLock;
    CVPixelBufferRef latest;
    float latestPose[13];
    bool latestHasPose;
    bool reportedVideoFormat;
}
- (void)configure;
- (void)clearFrame;
@end

@implementation TGFrontCamera
- (instancetype)init {
    self = [super init];
    if (self) {
        captureQueue = dispatch_queue_create("TinyGarden.FrontCamera", DISPATCH_QUEUE_SERIAL);
        frameLock = OS_UNFAIR_LOCK_INIT;
        framesQueue = dispatch_queue_create("TinyGarden.FrontFrames", DISPATCH_QUEUE_SERIAL);
        registration = [TGFrontRegistration new];
        wantsCapture = false;
        status = 0;
        stopping = false;
    }
    return self;
}

- (void)configure {
    AVCaptureDevice *device = [AVCaptureDevice defaultDeviceWithDeviceType:AVCaptureDeviceTypeBuiltInWideAngleCamera
        mediaType:AVMediaTypeVideo position:AVCaptureDevicePositionFront];
    AVCaptureDeviceInput *input = device ? [AVCaptureDeviceInput deviceInputWithDevice:device error:nil] : nil;
    AVCaptureSession *configured = [AVCaptureSession new];
    if (!input || ![configured canAddInput:input]) {
        status = -1;
        return;
    }

    [configured beginConfiguration];
    [configured addInput:input];
    if ([configured canSetSessionPreset:AVCaptureSessionPreset640x480])
        configured.sessionPreset = AVCaptureSessionPreset640x480;
    else if ([configured canSetSessionPreset:AVCaptureSessionPresetMedium])
        configured.sessionPreset = AVCaptureSessionPresetMedium;

    AVCaptureVideoDataOutput *output = [AVCaptureVideoDataOutput new];
    output.alwaysDiscardsLateVideoFrames = YES;
    output.videoSettings = @{(id)kCVPixelBufferPixelFormatTypeKey: @(kCVPixelFormatType_32BGRA)};
    if (![configured canAddOutput:output]) {
        [configured commitConfiguration];
        status = -1;
        return;
    }
    [configured addOutput:output];
    AVCaptureConnection *connection = [output connectionWithMediaType:AVMediaTypeVideo];
    if (connection.isVideoOrientationSupported)
        connection.videoOrientation = AVCaptureVideoOrientationPortrait;
    if (connection.isVideoMirroringSupported) {
        connection.automaticallyAdjustsVideoMirroring = NO;
        connection.videoMirrored = NO;
    }
    if (connection.isVideoStabilizationSupported)
        connection.preferredVideoStabilizationMode = AVCaptureVideoStabilizationModeOff;
    if (connection.isCameraIntrinsicMatrixDeliverySupported)
        connection.cameraIntrinsicMatrixDeliveryEnabled = YES;
    [output setSampleBufferDelegate:self queue:framesQueue];
    [configured commitConfiguration];
    session = configured;
}

- (void)captureOutput:(AVCaptureOutput *)output didOutputSampleBuffer:(CMSampleBufferRef)buffer
       fromConnection:(AVCaptureConnection *)connection {
    CVPixelBufferRef frame = CMSampleBufferGetImageBuffer(buffer);
    if (!frame)
        return;

    if (!wantsCapture)
        return;
    auto data = (__bridge NSData *)CMGetAttachment(buffer, kCMSampleBufferAttachmentKey_CameraIntrinsicMatrix, nullptr);
    if (!reportedVideoFormat) {
        reportedVideoFormat = true;
        NSLog(@"Tiny Garden front frame %zu × %zu, lens metadata length %lu.",
            CVPixelBufferGetWidth(frame), CVPixelBufferGetHeight(frame), (unsigned long)data.length);
    }
    float pose[13];
    bool hasPose = false;
    if (data.length == sizeof(simd_float3x3)) {
        simd_float3x3 lens;
        [data getBytes:&lens length:sizeof(lens)];
        [registration updateWithFrame:frame intrinsics:lens];
        hasPose = [registration readPose:pose] != 0;
    }
    os_unfair_lock_lock(&frameLock);
    if (wantsCapture) {
        if (latest)
            CVPixelBufferRelease(latest);
        latest = CVPixelBufferRetain(frame);
        latestHasPose = hasPose;
        if (hasPose)
            memcpy(latestPose, pose, sizeof(pose));
    }
    os_unfair_lock_unlock(&frameLock);
}

- (void)clearFrame {
    os_unfair_lock_lock(&frameLock);
    if (latest) {
        CVPixelBufferRelease(latest);
        latest = nullptr;
    }
    os_unfair_lock_unlock(&frameLock);
}

- (void)dealloc {
    if (latest)
        CVPixelBufferRelease(latest);
}
@end

extern "C" void *TGFrontPrepare() {
    TGFrontCamera *camera = [TGFrontCamera new];
    dispatch_async(camera->captureQueue, ^{ [camera configure]; });
    return (__bridge_retained void *)camera;
}

struct TGUnityNativeSession {
    int version;
    void *sessionPtr;
};

extern "C" void TGFrontScanRearTag(void *handle, const TGUnityNativeSession *nativeSession) {
    TGFrontCamera *camera = (__bridge TGFrontCamera *)handle;
    ARSession *rear = nativeSession && nativeSession->version == 1 ?
        (__bridge ARSession *)nativeSession->sessionPtr : nil;
    ARFrame *frame = rear.currentFrame;
    if (!frame)
        return;
    @synchronized(camera) {
        if (camera->rearScanPending)
            return;
        camera->rearScanPending = true;
    }
    double captured = CACurrentMediaTime();
    dispatch_async(camera->framesQueue, ^{
        float pose[9];
        int tag = 0;
        bool found = TGReadRearTag(frame, pose, tag);
        @synchronized(camera) {
            camera->rearTag = found ? tag : 0;
            camera->rearTagTime = captured;
            if (found)
                memcpy(camera->rearPose, pose, sizeof(pose));
            camera->rearScanPending = false;
        }
    });
}

extern "C" int TGFrontTakeRearTag(void *handle, float *pose) {
    TGFrontCamera *camera = (__bridge TGFrontCamera *)handle;
    @synchronized(camera) {
        int tag = camera->rearTag;
        camera->rearTag = 0;
        if (!tag || CACurrentMediaTime() - camera->rearTagTime > .45)
            return 0;
        memcpy(pose, camera->rearPose, sizeof(camera->rearPose));
        return tag;
    }
}

extern "C" void TGFrontSetTag(void *handle, int tag) {
    TGFrontCamera *camera = (__bridge TGFrontCamera *)handle;
    dispatch_async(camera->framesQueue, ^{ [camera->registration setTag:tag]; });
}

extern "C" void TGFrontStart(void *handle) {
    TGFrontCamera *camera = (__bridge TGFrontCamera *)handle;
    camera->wantsCapture = true;
    dispatch_async(camera->captureQueue, ^{
        if (!camera->wantsCapture || !camera->session)
            return;
        camera->status = 1;
        [camera->session startRunning];
        if (!camera->session.isRunning)
            camera->status = -1;
    });
}

static void QueueStop(TGFrontCamera *camera) {
    camera->wantsCapture = false;
    camera->stopping = true;
    dispatch_async(camera->captureQueue, ^{
        if (camera->session.isRunning)
            [camera->session stopRunning];
        dispatch_sync(camera->framesQueue, ^{
            [camera clearFrame];
            camera->reportedVideoFormat = false;
            [camera->registration resetPose];
        });
        camera->status = camera->session ? 0 : -1;
        camera->stopping = false;
    });
}

extern "C" void TGFrontStop(void *handle) {
    QueueStop((__bridge TGFrontCamera *)handle);
}

extern "C" int TGFrontStatus(void *handle) {
    TGFrontCamera *camera = (__bridge TGFrontCamera *)handle;
    return camera->stopping ? 2 : camera->status.load();
}

extern "C" int TGFrontCopyFrame(void *handle, void *destination, int capacity, int *width, int *height, float *pose, int *hasPose) {
    TGFrontCamera *camera = (__bridge TGFrontCamera *)handle;
    os_unfair_lock_lock(&camera->frameLock);
    CVPixelBufferRef frame = camera->latest;
    camera->latest = nullptr;
    *hasPose = frame && camera->latestHasPose;
    if (*hasPose)
        memcpy(pose, camera->latestPose, sizeof(camera->latestPose));
    os_unfair_lock_unlock(&camera->frameLock);
    if (!frame)
        return 0;

    const size_t w = CVPixelBufferGetWidth(frame);
    const size_t h = CVPixelBufferGetHeight(frame);
    if (w * h * 4 > (size_t)capacity) {
        CVPixelBufferRelease(frame);
        return -(int)(w * h * 4);
    }
    if (CVPixelBufferLockBaseAddress(frame, kCVPixelBufferLock_ReadOnly) != kCVReturnSuccess) {
        CVPixelBufferRelease(frame);
        return 0;
    }
    auto source = static_cast<const uint8_t *>(CVPixelBufferGetBaseAddress(frame));
    auto target = static_cast<uint8_t *>(destination);
    const size_t stride = CVPixelBufferGetBytesPerRow(frame);
    for (size_t row = 0; row < h; row++)
        std::memcpy(target + row * w * 4, source + row * stride, w * 4);
    CVPixelBufferUnlockBaseAddress(frame, kCVPixelBufferLock_ReadOnly);
    CVPixelBufferRelease(frame);
    *width = (int)w;
    *height = (int)h;
    return (int)(w * h * 4);
}

extern "C" void TGFrontDispose(void *handle) {
    TGFrontCamera *camera = (__bridge_transfer TGFrontCamera *)handle;
    QueueStop(camera);
}
