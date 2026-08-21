namespace BakeryPay.Backend.Services.FacialBiometrics;

public class FacialBiometricSettings
{
    public const string SectionName = "FacialBiometrics";
    public string DetectorModelPath { get; set; } = "Models/haarcascade_frontalface_default.xml";
    public double MatchThreshold { get; set; } = 0.75;
    public int MaximumImageBytes { get; set; } = 8 * 1024 * 1024;
    public string TemplateAlgorithm { get; set; } = "InsightFace";
    public string TemplateVersion { get; set; } = "buffalo_l";
}
