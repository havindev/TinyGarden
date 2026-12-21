#import <ARKit/ARKit.h>
#import <CoreImage/CoreImage.h>

@interface TGFrontRegistration : NSObject
- (void)setTag:(int)tag;
- (void)updateWithFrame:(CVPixelBufferRef)frame intrinsics:(simd_float3x3)lens;
- (int)readPose:(float *)pose;
- (void)resetPose;
@end

bool TGReadRearTag(ARFrame *frame, float *data, int &id);
