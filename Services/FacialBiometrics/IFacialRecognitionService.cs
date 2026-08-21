namespace BakeryPay.Backend.Services.FacialBiometrics;

public interface IFacialRecognitionService
{
    FacialTemplate CreateTemplate(byte[] imageBytes);
    double CalculateSimilarity(byte[] enrolledTemplate, byte[] presentedTemplate);
    bool IsMatch(byte[] enrolledTemplate, byte[] presentedTemplate);
}
