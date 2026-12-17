using SyncGithubReleaseToGitee.Handlers.Common;
using System;
using System.IO;
using System.Net.Http;

namespace SyncGithubReleaseToGitee.Handlers
{
    public class UploadFilesHandle : BaseHandle
    {
        public UploadFilesHandle(HandleContext context) : base(context)
        {

        }

        protected override void HandleInternal()
        {
            using (var client = new HttpClient())
            {
                Context.LastRelease.Assets.ForEach(x =>
                {
                    var retryCount = 0;
                    HttpResponseMessage response = null;
                    while (true)
                    {
                        try
                        {
                            Console.WriteLine($"uploading file '{x.Name}'");
                            var content = new MultipartFormDataContent
                            {
                                { new StringContent(Context.Parameter.GiteeToken), "access_token" },
                                { new StreamContent(File.OpenRead(x.FilePath)), "file",x.FilePath }
                            };
                            response = client.PostAsync($"https://gitee.com/api/v5/repos/{Context.Parameter.TargetRepo}/releases/{Context.ReleaseId}/attach_files?access_token={Context.Parameter.GiteeToken}", content).GetAwaiter().GetResult();
                            if (!response.IsSuccessStatusCode) throw new Exception($"upload file '{x.Name}' failed");
                            Console.WriteLine($"uploading file '{x.Name}' success");
                            return;
                        }
                        catch
                        {
                            retryCount++;
                            if (retryCount >= 5) throw new Exception("failed upload");
                            Console.WriteLine($"upload file '{x.Name}' failed:{response?.StatusCode},retry:{retryCount}");
                            Console.WriteLine($"url:https://gitee.com/api/v5/repos/{Context.Parameter.TargetRepo}/releases/{Context.ReleaseId}/attach_files");
                        }
                    }
                });
            }
        }
    }
}
