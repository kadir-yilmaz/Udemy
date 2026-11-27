namespace Udemy.PhotoStock.API.Options
{
    public class MinioOptions
    {
        public const string SectionName = "MinioOptions";

        public string Endpoint { get; set; } = "localhost:9000";
        public string AccessKey { get; set; } = "minioadmin";
        public string SecretKey { get; set; } = "Password12*";
        public string BucketName { get; set; } = "photos";
        public bool UseSSL { get; set; } = false;
        public string? PublicUrl { get; set; } = "http://localhost:9000";
    }
}
