import AVFoundation
import CoreImage
import Foundation

final class FrameWriter: NSObject, AVCaptureVideoDataOutputSampleBufferDelegate {
    private let context = CIContext(options: [.cacheIntermediates: false])
    private let colorSpace = CGColorSpaceCreateDeviceRGB()
    private let width = 480
    private let height = 270
    private lazy var pixels = Data(count: width * height * 4)
    private var lastFrame = -Double.infinity

    func captureOutput(_ output: AVCaptureOutput, didOutput sample: CMSampleBuffer, from connection: AVCaptureConnection) {
        let now = ProcessInfo.processInfo.systemUptime
        guard now - lastFrame >= 1.0 / 15, let pixelBuffer = CMSampleBufferGetImageBuffer(sample) else { return }
        lastFrame = now

        let image = CIImage(cvPixelBuffer: pixelBuffer)
        let scale = max(CGFloat(width) / image.extent.width, CGFloat(height) / image.extent.height)
        let resized = image.transformed(by: CGAffineTransform(scaleX: scale, y: scale))
        let bounds = CGRect(x: (resized.extent.width - CGFloat(width)) / 2,
                            y: (resized.extent.height - CGFloat(height)) / 2,
                            width: CGFloat(width), height: CGFloat(height))
        pixels.withUnsafeMutableBytes { buffer in
            guard let address = buffer.baseAddress else { return }
            context.render(resized, toBitmap: address, rowBytes: width * 4, bounds: bounds,
                           format: .BGRA8, colorSpace: colorSpace)
        }
        do { try FileHandle.standardOutput.write(contentsOf: pixels) }
        catch { exit(EXIT_FAILURE) }
    }
}

func fail(_ message: String) -> Never {
    FileHandle.standardError.write(Data((message + "\n").utf8))
    exit(EXIT_FAILURE)
}

let session = AVCaptureSession()
let writer = FrameWriter()

func continuityCamera() -> AVCaptureDevice? {
    if #available(macOS 14.0, *) {
        return AVCaptureDevice.DiscoverySession(deviceTypes: [.continuityCamera],
                                                mediaType: .video, position: .unspecified).devices.first
    }
    return nil
}

let useIPhone = CommandLine.arguments.contains("--iphone")
if CommandLine.arguments.contains("--check-iphone") {
    print(continuityCamera() == nil ? "iPhone camera unavailable" : "iPhone camera available")
    exit(EXIT_SUCCESS)
}

func startCapture() {
    let camera = useIPhone ? continuityCamera() :
        AVCaptureDevice.default(.builtInWideAngleCamera, for: .video, position: .unspecified)
    guard let camera else {
        fail(useIPhone ? "Connect your iPhone with Continuity Camera and try again." : "macOS reported no built-in camera.")
    }
    do {
        let input = try AVCaptureDeviceInput(device: camera)
        let output = AVCaptureVideoDataOutput()
        output.alwaysDiscardsLateVideoFrames = true
        output.setSampleBufferDelegate(writer, queue: DispatchQueue(label: "TinyGarden.Frames"))
        guard session.canAddInput(input), session.canAddOutput(output) else { fail("Camera session could not be configured.") }
        session.addInput(input)
        session.addOutput(output)
        session.startRunning()
        guard session.isRunning else { fail("Camera session could not start.") }
    } catch { fail(error.localizedDescription) }
}

switch AVCaptureDevice.authorizationStatus(for: .video) {
case .authorized:
    DispatchQueue.global().async { startCapture() }
case .notDetermined:
    AVCaptureDevice.requestAccess(for: .video) { allowed in
        guard allowed else { fail("macOS camera permission denied.") }
        startCapture()
    }
default:
    fail("macOS camera permission denied.")
}
RunLoop.main.run()
