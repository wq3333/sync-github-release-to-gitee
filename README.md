# sync-github-release-to-gitee
自动同步github的最新release到gitee(注意只会保留最新一版的release,其它release会自动删除)。

# 起步
* 需要在 https://gitee.com/profile/personal_access_tokens 新建一个token。
* 需要手动在gitee里面创建一个目标仓库。
* 需要在同步工作流中手动指定 Gitee 目标仓库 `target_repo`，格式为 `owner/repo`，例如 `my-gitee-name/my-repo`。它必须是 Gitee 上的仓库标识，不能使用 `${{ github.repository }}`；`repo` 只用于定位 GitHub 来源仓库。
* 在github中添加secrets(https://github.com/{owner}/{repo}/settings/secrets/actions) ,名称为GITEE_TOKEN,值为上一步骤生成的token。
* 添加一个工作流模板sync_release_to_gitee.yml
```yml
name: sync_release_to_gitee

on:
  workflow_run:
    workflows: ["release"] #your release workflow name
    types: [completed]
      
jobs:
  sync2gitee:
    permissions: write-all
    runs-on: windows-latest 
    steps:
    - name: getExeFile
      run: (new-object System.Net.WebClient).DownloadFile('https://github.com/wq3333/sync-github-release-to-gitee/releases/download/1.0.1/SyncGithubReleaseToGitee.exe','./SyncGithubReleaseToGitee.exe')

    - name: sync
      env:
        gitee_token: ${{secrets.GITEE_TOKEN}}
        github_token: ${{secrets.GITHUB_TOKEN}}
        repo: ${{github.repository}}
        target_repo: my-gitee-name/my-repo # 手动填写 Gitee 目标仓库，格式为 owner/repo
      run: ./SyncGithubReleaseToGitee.exe
```

`repo` 由工作流上下文提供，用来读取 GitHub 来源仓库的 Release；`target_repo` 不会从它推导，也不会回退到它。未设置或格式不正确时，程序会在开始同步前报错。
