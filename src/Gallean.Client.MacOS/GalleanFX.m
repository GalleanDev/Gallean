#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#import <MetalFX/MetalFX.h>

// Skia and MetalFX share textures and the same ordered Metal command queue.
@interface GalleanScale : NSObject
@property(nonatomic, strong) id<MTLCommandQueue> queue;
@property(nonatomic, strong) id<MTLFXSpatialScaler> scaler;
@property(nonatomic, strong) id<MTLTexture> input, output;
@property(atomic) BOOL failed;
@end

@implementation GalleanScale
@end

static id<MTLTexture> makeTexture(id<MTLDevice> device, NSUInteger width, NSUInteger height, MTLTextureUsage usage)
{
    MTLTextureDescriptor *descriptor =
        [MTLTextureDescriptor texture2DDescriptorWithPixelFormat:MTLPixelFormatBGRA8Unorm
                                                          width:width height:height mipmapped:NO];
    descriptor.storageMode = MTLStorageModePrivate;
    descriptor.usage = usage;

    return [device newTextureWithDescriptor:descriptor];
}

void *gallean_fx_create(void *queue, int width, int height, int outputWidth, int outputHeight, void **input, void **output)
{
    @autoreleasepool {
        if (!queue || width < 1 || height < 1 || width > outputWidth || height > outputHeight) {
            return NULL;
        }

        id<MTLCommandQueue> commands = (__bridge id<MTLCommandQueue>)queue;
        id<MTLDevice> device = commands.device;
        if (![MTLFXSpatialScalerDescriptor supportsDevice:device]) {
            return NULL;
        }

        MTLFXSpatialScalerDescriptor *descriptor = [MTLFXSpatialScalerDescriptor new];
        descriptor.inputWidth = width;
        descriptor.inputHeight = height;
        descriptor.outputWidth = outputWidth;
        descriptor.outputHeight = outputHeight;
        descriptor.colorTextureFormat = MTLPixelFormatBGRA8Unorm;
        descriptor.outputTextureFormat = MTLPixelFormatBGRA8Unorm;
        descriptor.colorProcessingMode = MTLFXSpatialScalerColorProcessingModePerceptual;

        GalleanScale *state = [GalleanScale new];
        state.queue = commands;
        state.scaler = [descriptor newSpatialScalerWithDevice:device];
        if (!state.scaler) {
            return NULL;
        }

        state.input = makeTexture(device, width, height,
            state.scaler.colorTextureUsage | MTLTextureUsageRenderTarget | MTLTextureUsageShaderRead);
        state.output = makeTexture(device, outputWidth, outputHeight,
            state.scaler.outputTextureUsage | MTLTextureUsageShaderRead);
        if (!state.input || !state.output) {
            return NULL;
        }

        *input = (__bridge void *)state.input;
        *output = (__bridge void *)state.output;

        return (__bridge_retained void *)state;
    }
}

int gallean_fx_run(void *ptr)
{
    @autoreleasepool {
        GalleanScale *state = (__bridge GalleanScale *)ptr;
        if (!state || state.failed) {
            return 0;
        }

        id<MTLCommandBuffer> commands = [state.queue commandBuffer];
        if (!commands) {
            return 0;
        }

        commands.label = @"Gallean MetalFX Spatial";
        state.scaler.colorTexture = state.input;
        state.scaler.outputTexture = state.output;
        [state.scaler encodeToCommandBuffer:commands];
        [commands addCompletedHandler:^(id<MTLCommandBuffer> result) {
            if (result.status == MTLCommandBufferStatusError) {
                state.failed = YES;
                NSLog(@"MetalFX disabled: %@", result.error.localizedDescription);
            }
        }];
        [commands commit];

        return 1;
    }
}

void gallean_fx_free(void *ptr)
{
    if (ptr) {
        CFRelease(ptr);
    }
}
