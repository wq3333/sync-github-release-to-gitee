using SyncGithubReleaseToGitee.Handlers.Common;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace SyncGithubReleaseToGitee.Handlers
{
    public class UploadFilesHandle : BaseHandle
    {
        public UploadFilesHandle(HandleContext context) : base(context)
        {

        }

        protected override void HandleInternal()
        {

            Context.LastRelease.Assets.ForEach(x =>
            {
                var retryCount = 0;
                HttpResponseMessage response = null;
                FileStream fileStream = null;
                while (true)
                {
                    try
                    {
                        using (var client = new HttpClient())
                        {
                            client.Timeout = TimeSpan.FromHours(24);
                            Console.WriteLine($"uploading file '{x.Name}'");
                            fileStream = new FileStream(x.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                            var content = new MultipartFormDataContent
                            {
                                { new StreamContent(fileStream), "file", x.Name }
                            };
                            var progressContent = new ProgressableHttpContent(content);
                            progressContent.ProgressChanged += (transferred, total) =>
                            {
                                double percent = total > 0 ? (double)transferred / total * 100 : 0;
                                Console.WriteLine($"uploading file '{x.Name}',progress:{percent:F2}%");
                            };
                            response = client.PostAsync($"https://gitee.com/api/v5/repos/{Context.Parameter.TargetRepo}/releases/{Context.ReleaseId}/attach_files?access_token={Uri.EscapeDataString(Context.Parameter.GiteeToken)}", progressContent).GetAwaiter().GetResult();
                            if (!response.IsSuccessStatusCode) throw new Exception($"upload file '{x.Name}' failed,error:{response.Content.ReadAsStringAsync().GetAwaiter().GetResult()}");
                            Console.WriteLine($"uploading file '{x.Name}' success");
                            return;
                        }
                    }
                    catch(Exception ex)
                    {
                        fileStream?.Close();
                        fileStream?.Dispose();
                        retryCount++;
                        if (retryCount >= 5) throw new Exception("failed upload");
                        Console.WriteLine($"upload file '{x.Name}' failed:{response?.StatusCode},error:{ex.Message},retry:{retryCount}");
                        Console.WriteLine($"url:https://gitee.com/api/v5/repos/{Context.Parameter.TargetRepo}/releases/{Context.ReleaseId}/attach_files");
                    }
                }
            });
        }
    }

    public class ProgressableHttpContent : HttpContent
    {
        private readonly HttpContent _innerContent;
        public long TotalBytes { get; }
        public long TransferredBytes { get; private set; }
        public event Action<long, long> ProgressChanged;

        public ProgressableHttpContent(HttpContent innerContent)
        {
            _innerContent = innerContent;
            TryComputeLength(out var length);
            TotalBytes = length;
            foreach (var header in _innerContent.Headers)
                Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext context)
        {
            using (var sourceStream = await _innerContent.ReadAsStreamAsync())
            {
                var buffer = new byte[16 * 1024]; // 16KB 分块
                int read;
                TransferredBytes = 0;

                while ((read = await sourceStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    await stream.WriteAsync(buffer, 0, read);
                    TransferredBytes += read;
                    ProgressChanged?.Invoke(TransferredBytes, TotalBytes);
                }
            }
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            var method = typeof(HttpContent).GetMethod("TryComputeLength", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (method == null) return false;
            var args = new object[] { (long)0 };
            if (!(bool)method.Invoke(_innerContent, args)) return false;
            length = (long)args[0];
            return true;
        }
    }
}
