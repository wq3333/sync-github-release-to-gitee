using System;
using SyncGithubReleaseToGitee.Extensions;

namespace SyncGithubReleaseToGitee
{
    public class Parameter
    {
        public string SourceRepo { get; set; }
        public string TargetRepo { get; set; }
        public string GithubToken { get; set; }
        public string GiteeToken { get; set; }
    }

    public static class ParameterExtension
    {
        public static Parameter GetParameter()
        {
            var parameter = new Parameter
            {
                SourceRepo = Environment.GetEnvironmentVariable("repo") ?? throw new ArgumentException("'repo' parameter required"),
                TargetRepo = NormalizeTargetRepo(Environment.GetEnvironmentVariable("target_repo")),
                GiteeToken = Environment.GetEnvironmentVariable("gitee_token") ?? throw new ArgumentException("'gitee_token' parameter required"),
                GithubToken = Environment.GetEnvironmentVariable("github_token") ?? throw new ArgumentException("'github_token' parameter required"),
            };
            Console.WriteLine(parameter.Serialize());
            return parameter;
        }

        public static string NormalizeTargetRepo(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("'target_repo' parameter required; expected Gitee repository in 'owner/repo' format");
            }

            var targetRepo = value.Trim();
            var segments = targetRepo.Split('/');
            if (segments.Length != 2 || !IsValidRepoSegment(segments[0]) || !IsValidRepoSegment(segments[1]))
            {
                throw new ArgumentException("'target_repo' must be a Gitee repository in 'owner/repo' format");
            }

            return targetRepo;
        }

        private static bool IsValidRepoSegment(string segment)
        {
            if (segment.Length == 0
                || segment == "."
                || segment == ".."
                || segment.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            foreach (var c in segment)
            {
                var isValid = (c >= 'a' && c <= 'z')
                    || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9')
                    || c == '.'
                    || c == '_'
                    || c == '-';
                if (!isValid)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
