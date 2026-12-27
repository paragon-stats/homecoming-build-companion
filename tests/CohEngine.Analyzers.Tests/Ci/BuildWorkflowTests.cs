using YamlDotNet.RepresentationModel;

namespace CohEngine.Analyzers.Tests.Ci;

/// <summary>The build workflow's check of the files a change touches, and the packaging action its <c>binary</c> job runs.</summary>
public sealed class BuildWorkflowTests
{
    private const string Step = "Check the changed text files";
    private const string PackageAction = "./.github/actions/package";

    [Theory]
    [InlineData("pull_request", true)]
    [InlineData("merge_group", true)]
    [InlineData("push", false)]
    public void The_changed_text_files_are_checked_on_pull_requests_and_in_the_merge_queue(string eventName, bool runs)
    {
        Assert.Equal(runs, Workflows.Admits(Workflows.Scalar(TextStep(), "if"), eventName));
    }

    [Fact]
    public void The_text_check_reads_the_diff_from_a_file_and_the_shas_from_env()
    {
        YamlMappingNode step = TextStep();
        string run = Workflows.Scalar(step, "run")!;
        YamlNode env = Workflows.Child(step, "env")!;

        Assert.Contains("git diff --name-only -z --diff-filter=d \"--output=$list\" \"$env:BASE_SHA...$env:HEAD_SHA\"", run, StringComparison.Ordinal);
        Assert.Contains("if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }", run, StringComparison.Ordinal);
        Assert.Contains("dotnet run scripts/dev/check-text-files.cs -- --files-from $list", run, StringComparison.Ordinal);
        Assert.DoesNotContain("${{", run, StringComparison.Ordinal);
        Assert.Equal("${{ github.event.pull_request.base.sha || github.event.merge_group.base_sha }}", Workflows.Scalar(env, "BASE_SHA"));
        Assert.Equal("${{ github.event.pull_request.head.sha || github.event.merge_group.head_sha }}", Workflows.Scalar(env, "HEAD_SHA"));
    }

    [Fact]
    public void The_binary_job_packages_the_exe_and_uploads_nothing()
    {
        List<YamlMappingNode> steps = [.. Workflows.Steps(Job("binary"))];
        YamlMappingNode package = steps.Single(step => string.Equals(Workflows.Scalar(step, "uses"), PackageAction, StringComparison.Ordinal));

        Assert.Equal("0.0.0", Workflows.Scalar(Workflows.Child(package, "with")!, "version"));
        Assert.DoesNotContain(steps, step => Workflows.Scalar(step, "uses")?.StartsWith("actions/upload-artifact@", StringComparison.Ordinal) == true);
    }

    // The runner gives a composite action's run step no default shell, and Dependabot does not watch the action's folder for pins.
    [Fact]
    public void Every_step_of_the_package_action_is_a_pwsh_run_step_with_its_inputs_in_env()
    {
        Assert.All(ActionSteps(), step =>
        {
            Assert.Equal("pwsh", Workflows.Scalar(step, "shell"));
            Assert.DoesNotContain("${{", Workflows.Scalar(step, "run")!, StringComparison.Ordinal);
        });
    }

    // A publish that restores for itself with -r keeps one runtime, which the lock file's two do not match in locked mode.
    [Fact]
    public void The_package_action_restores_from_the_lock_file_then_publishes_and_proves_the_exe_and_hashes_the_files_last()
    {
        int[] order =
        [
            RunIndex("dotnet restore src/CohEngine.Cli"),
            RunIndex("dotnet publish src/CohEngine.Cli -c Release -r win-x64 --no-restore"),
            RunIndex("validate $build --slotting"),
            RunIndex("dotnet tool restore"),
            RunIndex("Get-FileHash $file"),
        ];

        Assert.DoesNotContain(-1, order);
        Assert.Equal(order.Distinct().Order(), order);
    }

    [Fact]
    public void The_exe_is_proven_alone_against_a_committed_capture_and_with_another_directory_named()
    {
        string run = Run("validate $build --slotting");

        Assert.Contains("tests/fixtures/buildfile/builds/", run, StringComparison.Ordinal);
        Assert.Contains("tests/fixtures/cli/validate-mbd/", run, StringComparison.Ordinal);
        Assert.Contains("Set-Location $empty", run, StringComparison.Ordinal);
        Assert.Contains("--version", run, StringComparison.Ordinal);
        Assert.Contains("--help", run, StringComparison.Ordinal);
        Assert.Contains("$fixtures = Join-Path $PWD 'tests/fixtures/mids'", run, StringComparison.Ordinal);
        Assert.Contains("validate $build --slotting --mids-dir $fixtures", run, StringComparison.Ordinal);
        Assert.Contains("if ($exit -ne $LASTEXITCODE -or $found -cne $named)", run, StringComparison.Ordinal);
        Assert.Contains("' P-SET-003: '", run, StringComparison.Ordinal);
        Assert.Contains("--mids-dir $empty", run, StringComparison.Ordinal);
        Assert.Contains("E72", run, StringComparison.Ordinal);

        // The last command of the proof exits 1 on purpose, and the runner ends a pwsh step with the last exit code.
        Assert.EndsWith("exit 0", run.TrimEnd(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_sbom_must_hold_a_known_package_and_the_notices_must_name_every_shipped_one()
    {
        string run = Run("dotnet-CycloneDX");

        Assert.Contains("--set-version $env:VERSION", run, StringComparison.Ordinal);
        Assert.Contains("scope -eq 'required'", run, StringComparison.Ordinal);
        Assert.Contains("name -eq 'ModelContextProtocol'", run, StringComparison.Ordinal);
        Assert.Contains("Get-Content THIRD-PARTY-NOTICES.txt", run, StringComparison.Ordinal);
    }

    [Fact]
    public void The_checksum_list_covers_the_four_files_beside_it()
    {
        string run = Run("Get-FileHash $file");

        Assert.Contains("foreach ($file in 'coh-engine.exe', 'coh-engine.cdx.json', 'LICENSE', 'THIRD-PARTY-NOTICES.txt')", run, StringComparison.Ordinal);
        Assert.Contains("ToLowerInvariant()", run, StringComparison.Ordinal);
    }

    private static List<YamlMappingNode> ActionSteps() =>
        [.. Workflows.Steps((YamlMappingNode)Workflows.Load(Path.Join(Workflows.RepositoryRoot, PackageAction, "action.yml"))["runs"])];

    private static int RunIndex(string command) =>
        ActionSteps().FindIndex(step => Workflows.Scalar(step, "run")!.Contains(command, StringComparison.Ordinal));

    private static string Run(string command) =>
        Workflows.Scalar(ActionSteps().Single(step => Workflows.Scalar(step, "run")!.Contains(command, StringComparison.Ordinal)), "run")!;

    private static YamlMappingNode Job(string name) =>
        Workflows.Jobs(Workflows.LoadWorkflow("build.yml")).Single(pair => string.Equals(pair.Key, name, StringComparison.Ordinal)).Value;

    private static YamlMappingNode TextStep() =>
        Workflows.Steps(Workflows.Jobs(Workflows.LoadWorkflow("build.yml")).Single(pair => string.Equals(pair.Key, "build", StringComparison.Ordinal)).Value)
            .Single(step => string.Equals(Workflows.Scalar(step, "name"), Step, StringComparison.Ordinal));
}
