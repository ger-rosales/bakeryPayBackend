using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using OpenCvSharp;
using OpenCvSharp.Face;

namespace BakeryPay.Backend.Services.FacialBiometrics;

public sealed class OpenCvFacialRecognitionService : IFacialRecognitionService, IDisposable
{
    private readonly CascadeClassifier _detector;
    private readonly FacemarkLBF _landmarkDetector;
    private readonly InferenceSession _session;
    private readonly string _inputName;
    private readonly double _matchThreshold;

    public OpenCvFacialRecognitionService(IWebHostEnvironment environment, IOptions<FacialBiometricSettings> settings)
    {
        var detectorPath = Path.Combine(environment.ContentRootPath, settings.Value.DetectorModelPath);
        var landmarksPath = Path.Combine(environment.ContentRootPath, "Models", "lbfmodel.yaml");
        var recognizerPath = Path.Combine(environment.ContentRootPath, "Models", "face_recognition_sface_2021dec.onnx");
        if (!File.Exists(detectorPath) || !File.Exists(recognizerPath) || !File.Exists(landmarksPath)) throw new InvalidOperationException("Los modelos faciales no están instalados en el servidor.");
        _detector = new CascadeClassifier(detectorPath);
        _landmarkDetector = FacemarkLBF.Create();
        _landmarkDetector.LoadModel(landmarksPath);
        _session = new InferenceSession(recognizerPath);
        _inputName = _session.InputMetadata.Keys.Single();
        _matchThreshold = settings.Value.MatchThreshold;
    }

    public FacialTemplate CreateTemplate(byte[] imageBytes)
    {
        if (imageBytes.Length == 0 || imageBytes.Length > 8 * 1024 * 1024) throw new InvalidOperationException("La imagen facial no es válida.");
        using var image = Mat.FromImageData(imageBytes, ImreadModes.Color);
        if (image.Empty()) throw new InvalidOperationException("No se pudo leer la imagen facial.");
        using var grayscale = new Mat(); Cv2.CvtColor(image, grayscale, ColorConversionCodes.BGR2GRAY);
        Cv2.MeanStdDev(grayscale, out var brightness, out var contrast);
        if (brightness.Val0 < 65 || brightness.Val0 > 205 || contrast.Val0 < 20) throw new InvalidOperationException("La iluminación de la imagen no es suficiente o no es uniforme.");
        var faces = _detector.DetectMultiScale(grayscale, 1.1, 5, HaarDetectionTypes.ScaleImage, new Size(100, 100));
        if (faces.Length != 1) throw new InvalidOperationException(faces.Length == 0 ? "No se detectó un rostro en la imagen." : "La imagen debe contener exactamente un rostro.");
        using var faceRectangles = InputArray.Create(new[] { faces[0] });
        if (!_landmarkDetector.Fit(image, faceRectangles, out Point2f[][] landmarks) || landmarks.Length != 1)
            throw new InvalidOperationException("No se pudieron detectar los puntos faciales para alinear el rostro.");
        var points = landmarks[0];
        var leftEye = new Point2f((points[36].X + points[39].X) / 2, (points[36].Y + points[39].Y) / 2);
        var rightEye = new Point2f((points[42].X + points[45].X) / 2, (points[42].Y + points[45].Y) / 2);
        var source = new[] { leftEye, rightEye, points[30] };
        var target = new[] { new Point2f(38, 42), new Point2f(74, 42), new Point2f(56, 64) };
        using var transform = Cv2.GetAffineTransform(source, target);
        using var resized = new Mat(); Cv2.WarpAffine(image, resized, transform, new Size(112, 112));
        var tensor = new DenseTensor<float>(new[] { 1, 3, 112, 112 });
        for (var y = 0; y < 112; y++) for (var x = 0; x < 112; x++) { var p = resized.At<Vec3b>(y, x); tensor[0, 0, y, x] = (p.Item0 - 127.5f) / 128f; tensor[0, 1, y, x] = (p.Item1 - 127.5f) / 128f; tensor[0, 2, y, x] = (p.Item2 - 127.5f) / 128f; }
        using var results = _session.Run(new[] { NamedOnnxValue.CreateFromTensor(_inputName, tensor) });
        var values = results.First().AsTensor<float>().ToArray(); var bytes = new byte[values.Length * 4];
        for (var i = 0; i < values.Length; i++) BitConverter.GetBytes(values[i]).CopyTo(bytes, i * 4);
        return new FacialTemplate(bytes, Math.Min(1m, Math.Round((decimal)(faces[0].Width * faces[0].Height) / 40000m, 4)));
    }

    public double CalculateSimilarity(byte[] a, byte[] b) { if (a.Length == 0 || a.Length != b.Length || a.Length % 4 != 0) return 0; double dot = 0, aa = 0, bb = 0; for (var i = 0; i < a.Length; i += 4) { var x = BitConverter.ToSingle(a, i); var y = BitConverter.ToSingle(b, i); dot += x * y; aa += x * x; bb += y * y; } return dot / (Math.Sqrt(aa) * Math.Sqrt(bb)); }
    public bool IsMatch(byte[] a, byte[] b) => CalculateSimilarity(a, b) >= _matchThreshold;
    public void Dispose() { _detector.Dispose(); _landmarkDetector.Dispose(); _session.Dispose(); }
}
