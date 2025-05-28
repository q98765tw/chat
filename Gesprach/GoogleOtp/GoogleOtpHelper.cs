using OtpNet;
using QRCoder;

namespace Gesprach.GoogleOtp
{
    public class GoogleOtpHelper
    {
        public static string GenerateSecretKey()
        {
            return Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));
        }

        public static bool VerifyOtpCode(string secretKey, string code)
        {
            var totp = new Totp(Base32Encoding.ToBytes(secretKey));
            return totp.VerifyTotp(code, out _, new VerificationWindow(2, 2));
        }

        public static string GenerateQrCodeSvgBase64(string secretKey, string account, string issuer)
        {
            var otpAuthUrl = $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(account)}?secret={secretKey}&issuer={Uri.EscapeDataString(issuer)}";

            using var qrGenerator = new QRCodeGenerator();
            var qrCodeData = qrGenerator.CreateQrCode(otpAuthUrl, QRCodeGenerator.ECCLevel.Q);
            var svgQrCode = new SvgQRCode(qrCodeData);
            var svg = svgQrCode.GetGraphic(5);

            // 轉為 base64 方便給前端 img src
            var base64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(svg));
            return $"data:image/svg+xml;base64,{base64}";
        }
    }
}
