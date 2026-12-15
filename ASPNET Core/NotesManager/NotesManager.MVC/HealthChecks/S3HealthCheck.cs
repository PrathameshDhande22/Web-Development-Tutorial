using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Net;

namespace NotesManager.MVC.HealthChecks
{
    // Implementing the custom health check
    public class S3HealthCheck : IHealthCheck
    {
        private readonly IConfiguration _configuration;
        private readonly IAmazonS3 amazonS3;

        public S3HealthCheck(IConfiguration configuration, IAmazonS3 amazonS3)
        {
            _configuration = configuration;
            this.amazonS3 = amazonS3;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            string bucketname = _configuration.GetValue<string>("AWS_BucketName") ?? string.Empty;
            if (string.IsNullOrWhiteSpace(bucketname))
            {
                // Returning the Healthcheck result
                return HealthCheckResult.Unhealthy("Bucket Name not provided");
            }

            try
            {
                HeadBucketResponse response = await amazonS3.HeadBucketAsync(new()
                {
                    BucketName = bucketname,
                });

                if (response.HttpStatusCode == HttpStatusCode.OK)
                {
                    return HealthCheckResult.Healthy("AWS S3 is accessible");
                }
                return HealthCheckResult.Unhealthy("AWS S3 Health check failed");
            }
            catch (AmazonS3Exception ex)
            {
                return HealthCheckResult.Unhealthy(
                    "AWS S3 health check failed.",
                    ex);
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy(
                    "Unable to connect to AWS S3.",
                    ex);
            }
        }
    }
}
