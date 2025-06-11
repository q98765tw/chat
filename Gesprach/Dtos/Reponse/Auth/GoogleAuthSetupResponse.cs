namespace Gesprach.Dtos.Reponse.Auth
{
    public class GoogleAuthSetupResponse
    {
        public string QrCodeSvgBase64 { get; set; }
        public string SecretKey { get; set; }
    }
}
