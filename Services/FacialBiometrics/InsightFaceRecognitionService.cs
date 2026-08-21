using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace BakeryPay.Backend.Services.FacialBiometrics;

public sealed class InsightFaceRecognitionService : IFacialRecognitionService
{
    private readonly string _scriptPath;
    private readonly ILogger<InsightFaceRecognitionService> _logger;

    public InsightFaceRecognitionService(IWebHostEnvironment environment, ILogger<InsightFaceRecognitionService> logger)
    {
        _scriptPath = Path.Combine(environment.ContentRootPath, "..", "facial_engine", "face_engine.py");
        _logger = logger;
    }

    public FacialTemplate CreateTemplate(byte[] imageBytes)
    {
        var request = JsonSerializer.Serialize(new { imageBase64 = Convert.ToBase64String(imageBytes) });
        if (!File.Exists(_scriptPath))
            throw new InvalidOperationException("No se encontró el motor facial local (face_engine.py).");

        var startInfo = new ProcessStartInfo("python", $"\"{_scriptPath}\"")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(_scriptPath)!
        };
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("No se pudo iniciar el motor facial local.");
        process.StandardInput.Write(request);
        process.StandardInput.Close();
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(90_000))
        {
            process.Kill(entireProcessTree: true);
            throw new InvalidOperationException("El motor facial tardó demasiado. Verifique que los modelos locales estén instalados.");
        }

        Task.WaitAll(outputTask, errorTask);
        var output = outputTask.Result.Trim();
        var error = errorTask.Result.Trim();
        InsightFaceResult? result = null;
        try
        {
            // El motor puede escribir diagnósticos; la última línea JSON es su respuesta.
            var responseLine = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
            result = JsonSerializer.Deserialize<InsightFaceResult>(responseLine ?? string.Empty, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Respuesta no válida del motor facial. Salida: {Output}; error: {Error}", output, error);
            throw new InvalidOperationException("El motor facial local no devolvió una respuesta válida. Revise los modelos instalados.");
        }

        if (process.ExitCode != 0 || result?.Error is not null || result?.Embedding is null)
        {
            _logger.LogError("Motor facial finalizó con código {ExitCode}. Salida: {Output}; error: {Error}", process.ExitCode, output, error);
            throw new InvalidOperationException(result?.Error ?? (string.IsNullOrWhiteSpace(error) ? "No se pudo generar la plantilla facial." : error));
        }
        var bytes = new byte[result.Embedding.Length * sizeof(float)];
        for (var i = 0; i < result.Embedding.Length; i++) BitConverter.GetBytes(result.Embedding[i]).CopyTo(bytes, i * sizeof(float));
        return new FacialTemplate(bytes, 1m);
    }

    public double CalculateSimilarity(byte[] a, byte[] b)
    {
        if (a.Length == 0 || a.Length != b.Length || a.Length % 4 != 0) return 0;
        double dot = 0, aa = 0, bb = 0;
        for (var i = 0; i < a.Length; i += 4) { var x = BitConverter.ToSingle(a, i); var y = BitConverter.ToSingle(b, i); dot += x * y; aa += x * x; bb += y * y; }
        return dot / (Math.Sqrt(aa) * Math.Sqrt(bb));
    }

    public bool IsMatch(byte[] a, byte[] b) => CalculateSimilarity(a, b) >= .45;
    private sealed class InsightFaceResult { public float[]? Embedding { get; set; } public string? Error { get; set; } }
}
