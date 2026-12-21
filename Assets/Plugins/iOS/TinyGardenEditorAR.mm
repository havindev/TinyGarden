#import <arpa/inet.h>
#import <ARKit/ARKit.h>
#import <CoreImage/CoreImage.h>
#import <Network/Network.h>
#import <UIKit/UIKit.h>

@interface TGEditorARStream : NSObject <ARSessionDelegate>
@property(nonatomic, strong) ARSession *session;
@property(nonatomic, strong) CIContext *context;
@property(nonatomic, strong) nw_connection_t connection;
@property(nonatomic, strong) dispatch_queue_t queue;
@property(nonatomic, copy) NSString *token;
@property(nonatomic, copy) NSString *epoch;
@property(nonatomic) BOOL ready;
@property(nonatomic) BOOL sending;
@property(nonatomic) NSTimeInterval lastFrame;
@end

static TGEditorARStream *stream;

static NSArray *TGVector(simd_float4 v) {
    return @[@(v.x), @(v.y), @(-v.z)];
}

@implementation TGEditorARStream

- (void)connect:(NSString *)host {
    self.queue = dispatch_queue_create("TinyGarden.EditorAR", DISPATCH_QUEUE_SERIAL);
    self.context = [CIContext context];
    self.epoch = NSUUID.UUID.UUIDString;
    nw_endpoint_t endpoint = nw_endpoint_create_host(host.UTF8String, "42171");
    nw_parameters_t parameters = nw_parameters_create_secure_tcp(NW_PARAMETERS_DISABLE_PROTOCOL,
        NW_PARAMETERS_DEFAULT_CONFIGURATION);
    self.connection = nw_connection_create(endpoint, parameters);
    nw_connection_set_queue(self.connection, self.queue);
    __weak TGEditorARStream *weakSelf = self;
    nw_connection_set_state_changed_handler(self.connection, ^(nw_connection_state_t state, nw_error_t error) {
        TGEditorARStream *owner = weakSelf;
        if (!owner) return;
        if (state == nw_connection_state_ready) {
            owner.ready = YES;
        } else if (state == nw_connection_state_failed || state == nw_connection_state_cancelled) {
            owner.ready = NO;
            [owner.session pause];
            NSLog(@"Tiny Garden Editor AR disconnected.");
        }
    });
    nw_connection_start(self.connection);
    self.session = [ARSession new];
    self.session.delegate = self;
    self.session.delegateQueue = self.queue;
    ARWorldTrackingConfiguration *config = [ARWorldTrackingConfiguration new];
    config.planeDetection = ARPlaneDetectionHorizontal;
    [self.session runWithConfiguration:config];
}

- (void)session:(ARSession *)session didUpdateFrame:(ARFrame *)frame {
    if (!self.ready || self.sending || frame.timestamp - self.lastFrame < 1.0 / 18.0)
        return;
    self.lastFrame = frame.timestamp;
    const CGSize size = CGSizeMake(480, 854);
    CIImage *image = [CIImage imageWithCVPixelBuffer:frame.capturedImage];
    CGSize source = image.extent.size;
    CGAffineTransform display = [frame displayTransformForOrientation:UIInterfaceOrientationPortrait viewportSize:size];
    // Convert Core Image's bottom-left origin through ARKit's top-left normalized viewport.
    CGAffineTransform pixels = CGAffineTransformMake(display.a * size.width / source.width,
        -display.b * size.height / source.width, -display.c * size.width / source.height,
        display.d * size.height / source.height, (display.c + display.tx) * size.width,
        (1 - display.d - display.ty) * size.height);
    CIImage *portrait = [[image imageByApplyingTransform:pixels] imageByCroppingToRect:
        CGRectMake(0, 0, size.width, size.height)];
    CGColorSpaceRef color = CGColorSpaceCreateDeviceRGB();
    NSData *jpeg = [self.context JPEGRepresentationOfImage:portrait colorSpace:color options:@{}];
    CGColorSpaceRelease(color);
    if (!jpeg.length)
        return;

    ARCamera *camera = frame.camera;
    simd_float4x4 pose = simd_inverse([camera viewMatrixForOrientation:UIInterfaceOrientationPortrait]);
    simd_float4x4 lens = [camera projectionMatrixForOrientation:UIInterfaceOrientationPortrait
        viewportSize:size zNear:.03 zFar:30];
    NSMutableArray *planes = [NSMutableArray array];
    for (ARAnchor *anchor in frame.anchors) {
        if (![anchor isKindOfClass:ARPlaneAnchor.class])
            continue;
        ARPlaneAnchor *plane = (ARPlaneAnchor *)anchor;
        NSInteger count = plane.geometry.boundaryVertexCount;
        if (count < 3 || planes.count >= 64)
            continue;
        NSMutableArray *points = [NSMutableArray array];
        const simd_float3 *vertices = plane.geometry.boundaryVertices;
        for (NSInteger i = 0; i < count; i++) {
            simd_float3 point = vertices[i];
            [points addObjectsFromArray:TGVector(simd_mul(anchor.transform,
                (simd_float4){point.x, point.y, point.z, 1}))];
        }
        [planes addObject:@{@"points": points}];
    }

    NSDictionary *metadata = @{@"token": self.token, @"epoch": self.epoch,
        @"tracked": @(camera.trackingState == ARTrackingStateNormal),
        @"position": TGVector(pose.columns[3]), @"up": TGVector(pose.columns[1]),
        @"forward": TGVector(-pose.columns[2]),
        @"lens": @[@(lens.columns[0].x), @(lens.columns[1].y),
                   @(lens.columns[2].x), @(lens.columns[2].y)], @"planes": planes};
    NSData *json = [NSJSONSerialization dataWithJSONObject:metadata options:0 error:nil];
    if (!json.length || json.length > 524288 || jpeg.length > 1048576)
        return;
    uint32_t lengths[] = {htonl((uint32_t)json.length), htonl((uint32_t)jpeg.length)};
    NSMutableData *frameData = [NSMutableData dataWithBytes:lengths length:sizeof(lengths)];
    [frameData appendData:json];
    [frameData appendData:jpeg];
    NSData *packet = [frameData copy];
    dispatch_data_t bytes = dispatch_data_create(packet.bytes, packet.length, self.queue, ^{ (void)packet; });
    self.sending = YES;
    nw_connection_send(self.connection, bytes, NW_CONNECTION_DEFAULT_MESSAGE_CONTEXT, true, ^(nw_error_t error) {
        self.sending = NO;
        if (error) nw_connection_cancel(self.connection);
    });
}
@end

extern "C" bool TinyGardenStartEditorAR() {
    NSArray<NSString *> *args = NSProcessInfo.processInfo.arguments;
    NSUInteger index = [args indexOfObject:@"--tiny-garden-editor-ar"];
    if (index == NSNotFound || args.count - index < 3)
        return false;
    if (stream) return true;

    void (^start)(void) = ^{
        if (!ARWorldTrackingConfiguration.isSupported) {
            NSLog(@"Tiny Garden Editor AR needs ARKit world tracking.");
            return;
        }
        stream = [TGEditorARStream new];
        stream.token = args[index + 2];
        [stream connect:args[index + 1]];
    };
    if (NSThread.isMainThread) start();
    else dispatch_async(dispatch_get_main_queue(), start);
    return true;
}
