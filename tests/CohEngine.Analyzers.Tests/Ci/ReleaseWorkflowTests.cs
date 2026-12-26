using YamlDotNet.RepresentationModel;

namespace CohEngine.Analyzers.Tests.Ci;

/// <summary>The release workflow: cut the tag, build without write access, publish the release complete, then write its notes.</summary>
public sealed class ReleaseWorkflowTests
{
    private const string Write = "write";
    private const string Unpublished = "steps.probe.outputs.published != 'true'";

    private static readonly string[] Assets = ["coh-engine.exe", "coh-engine.cdx.json", "LICENSE", "THIRD-PARTY-NOTICES.txt", "SHA256SUMS"];

    // A job after a skipped one is skipped too unless its condition holds a status function, and a retry skips the release job.
    [Theory]
    [InlineData("release", "inputs.tag == ''")]
    [InlineData("build", "${{ !cancelled() && (inputs.tag != '' || (needs.release.result == 'success' && needs.release.outputs.released == 'true')) }}")]
    [InlineData("publish", "${{ !cancelled() && needs.build.result == 'success' }}")]
    [InlineData("notes", "${{ !cancelled() && needs.publish.result == 'success' }}")]
    public void Each_job_runs_only_when_the_one_it_needs_did_its_work(string job, string condition)
    {
        Assert.Equal(condition, Workflows.Scalar(Job(job), "if"));
    }

    [Fact]
    public void Each_job_holds_only_the_permissions_it_needs()
    {
        Assert.Equal(
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["build"] = "contents: read",
                ["notes"] = "contents: write",
                ["publish"] = "contents: write, id-token: write, attestations: write",
                ["release"] = "contents: write",
            },
            new SortedDictionary<string, string>(Jobs().ToDictionary(job => job.Key, job => string.Join(", ", Permissions(job.Value).Select(pair => $"{pair.Key}: {pair.Value}")), StringComparer.Ordinal), StringComparer.Ordinal));
    }

    // A restore, a build and a .NET tool all run code that packages ship.
    [Fact]
    public void No_job_with_write_access_runs_dotnet()
    {
        IEnumerable<YamlMappingNode> steps = Jobs().Where(job => Permissions(job.Value).Any(pair => string.Equals(pair.Value, Write, StringComparison.Ordinal))).SelectMany(job => Workflows.Steps(job.Value));

        Assert.All(steps, step =>
        {
            Assert.DoesNotContain("dotnet", Workflows.Scalar(step, "run") ?? string.Empty, StringComparison.Ordinal);
            Assert.DoesNotContain("dotnet", Uses(step), StringComparison.Ordinal);
            Assert.False(Uses(step).StartsWith("./", StringComparison.Ordinal), Uses(step));
        });
    }

    [Fact]
    public void Only_the_job_that_pushes_the_tag_keeps_the_checkout_credentials()
    {
        List<string> keeping =
        [
            .. Jobs().Where(job => Workflows.Steps(job.Value).Any(step => IsCheckout(step) && !string.Equals(With(step, "persist-credentials"), "false", StringComparison.Ordinal))).Select(job => job.Key),
        ];

        Assert.Equal(["release"], keeping);
    }

    [Fact]
    public void No_run_step_takes_an_expression_into_its_script()
    {
        Assert.All(Jobs().SelectMany(job => Workflows.Steps(job.Value)), step => Assert.DoesNotContain("${{", Workflows.Scalar(step, "run") ?? string.Empty, StringComparison.Ordinal));
    }

    [Fact]
    public void The_release_job_pushes_the_tag_only_and_refuses_a_tag_left_without_a_release()
    {
        YamlMappingNode job = Job("release");
        YamlMappingNode check = StepWith(job, "git tag --points-at HEAD");
        YamlNode outputs = Workflows.Child(job, "outputs")!;

        Assert.Equal("false", With(StepUsing(job, "paragon-stats/github-actions/release@"), "vcs-release"));
        Assert.Equal("${{ steps.release.outputs.released }}", Workflows.Scalar(outputs, "released"));
        Assert.Equal("${{ steps.release.outputs.tag }}", Workflows.Scalar(outputs, "tag"));
        Assert.Equal("steps.release.outputs.released != 'true'", Workflows.Scalar(check, "if"));
        Assert.Contains("HTTP 404", Workflows.Scalar(check, "run"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_build_job_builds_a_checked_tag_from_main_and_packages_it_as_the_binary_check_does()
    {
        YamlMappingNode job = Job("build");
        List<YamlMappingNode> steps = [.. Workflows.Steps(job)];
        YamlMappingNode check = StepWith(job, "refs/heads/main");
        YamlMappingNode checkout = steps.Single(IsCheckout);
        YamlMappingNode package = StepUsing(job, "./.github/actions/package");
        YamlMappingNode upload = StepUsing(job, "actions/upload-artifact@");

        Assert.Same(steps[0], check);
        Assert.Equal("${{ inputs.tag || needs.release.outputs.tag }}", Workflows.Scalar(Workflows.Child(check, "env")!, "TAG"));
        Assert.Contains(@"'^v[0-9]+\.[0-9]+\.[0-9]+\z'", Workflows.Scalar(check, "run"), StringComparison.Ordinal);
        Assert.Equal("${{ steps.tag.outputs.tag }}", Workflows.Scalar(Workflows.Child(job, "outputs")!, "tag"));

        Assert.Equal("refs/tags/${{ steps.tag.outputs.tag }}", With(checkout, "ref"));
        Assert.Equal("0", With(checkout, "fetch-depth"));
        Assert.True(steps.IndexOf(StepWith(job, "git merge-base --is-ancestor HEAD origin/main")) < steps.IndexOf(package));

        Assert.Equal("${{ steps.tag.outputs.version }}", With(package, "version"));
        Assert.True(steps.IndexOf(package) < steps.IndexOf(StepWith(job, "'coh-engine.exe') --version")));
        Assert.Equal("${{ steps.package.outputs.folder }}", With(upload, "path"));
        Assert.Equal("error", With(upload, "if-no-files-found"));
    }

    // A release published twice would get a second attestation, which is public and cannot be withdrawn.
    [Fact]
    public void The_publish_job_looks_for_the_release_first_and_skips_every_later_step_when_it_is_complete()
    {
        YamlMappingNode job = Job("publish");
        List<YamlMappingNode> steps = [.. Workflows.Steps(job)];
        string probe = Workflows.Scalar(steps[0], "run")!;

        Assert.Equal("probe", Workflows.Scalar(steps[0], "id"));
        Assert.Contains("HTTP 404", probe, StringComparison.Ordinal);
        Assert.All(Assets, asset => Assert.Contains($" {asset}", probe, StringComparison.Ordinal));
        Assert.All(steps.Skip(1), step => Assert.Equal(Unpublished, Workflows.Scalar(step, "if")));
        Assert.DoesNotContain(steps, IsCheckout);
        Assert.Equal("${{ github.repository }}", Workflows.Scalar(Workflows.Child(job, "env")!, "GH_REPO"));
        Assert.Equal("${{ needs.build.outputs.tag }}", Workflows.Scalar(Workflows.Child(job, "env")!, "TAG"));
    }

    // Anyone who can publish can upload five files with the right names.
    [Fact]
    public void A_published_release_counts_as_complete_only_when_this_workflow_attested_its_exe()
    {
        string probe = Workflows.Scalar(Workflows.Steps(Job("publish")).First(), "run")!;
        int download = probe.IndexOf("gh release download \"$TAG\" --pattern coh-engine.exe --dir \"$RUNNER_TEMP/published\"", StringComparison.Ordinal);
        int verify = probe.IndexOf("if ! gh attestation verify \"$RUNNER_TEMP/published/coh-engine.exe\" -R \"$GITHUB_REPOSITORY\"", StringComparison.Ordinal);
        int complete = probe.IndexOf("published=true", StringComparison.Ordinal);

        Assert.InRange(download, 0, verify);
        Assert.InRange(verify, 0, complete);
        Assert.All(
            ["--signer-workflow \"$GITHUB_REPOSITORY/.github/workflows/release.yml\"", "--source-ref refs/heads/main", "exit 1"],
            text => Assert.Contains(text, probe[verify..complete], StringComparison.Ordinal));
    }

    [Fact]
    public void The_release_is_created_once_with_every_file_after_the_checksums_and_the_attestation()
    {
        YamlMappingNode job = Job("publish");
        List<YamlMappingNode> steps = [.. Workflows.Steps(job)];
        YamlMappingNode attest = StepUsing(job, "actions/attest@");
        YamlMappingNode create = StepWith(job, "gh release create");
        string command = Workflows.Scalar(create, "run")!.Split("gh release create")[1];

        Assert.Equal("release/coh-engine.exe", With(attest, "subject-path"));
        Assert.Null(With(attest, "sbom-path"));
        Assert.True(steps.IndexOf(StepWith(job, "sha256sum --check")) < steps.IndexOf(attest));
        Assert.True(steps.IndexOf(attest) < steps.IndexOf(create));
        Assert.All(Assets, asset => Assert.Contains($" {asset} ", command, StringComparison.Ordinal));
        Assert.Contains("--verify-tag", command, StringComparison.Ordinal);
        Assert.DoesNotContain("--draft", command, StringComparison.Ordinal);
    }

    // Players download from /releases/latest, so a late publish of an older version must not become the latest.
    [Fact]
    public void A_release_older_than_a_published_one_does_not_take_the_latest_mark()
    {
        string run = Workflows.Scalar(StepWith(Job("publish"), "gh release create"), "run")!;
        int condition = run.IndexOf("if [ \"$highest\" != \"$TAG\" ]; then", StringComparison.Ordinal);

        Assert.InRange(condition, 0, run.IndexOf("latest=(--latest=false)", StringComparison.Ordinal));
        Assert.Contains("\"${latest[@]}\"", run.Split("gh release create")[1], StringComparison.Ordinal);
    }

    [Fact]
    public void No_step_changes_a_published_release()
    {
        string scripts = string.Join('\n', Jobs().SelectMany(job => Workflows.Steps(job.Value)).Select(step => Workflows.Scalar(step, "run")));

        Assert.All(["gh release upload", "gh release edit", "gh release delete", "--clobber", "-X "], change => Assert.DoesNotContain(change, scripts, StringComparison.Ordinal));
    }

    [Fact]
    public void A_token_reaches_only_the_run_steps_that_call_gh()
    {
        Assert.All(Jobs(), job =>
        {
            Assert.Null(Workflows.Child(job.Value, "env") is { } env ? Workflows.Scalar(env, "GH_TOKEN") : null);
            Assert.All(Workflows.Steps(job.Value), step => Assert.Equal(
                Workflows.Scalar(step, "run")?.Contains("gh ", StringComparison.Ordinal) == true,
                Workflows.Child(step, "env") is { } own && Workflows.Scalar(own, "GH_TOKEN") is not null));
        });
    }

    // python-semantic-release refuses a detached checkout, so the notes come from the branch.
    [Fact]
    public void The_notes_job_writes_the_notes_from_main_and_then_checks_that_the_release_is_locked()
    {
        YamlMappingNode job = Job("notes");
        List<YamlMappingNode> steps = [.. Workflows.Steps(job)];
        YamlMappingNode checkout = steps.Single(IsCheckout);
        YamlMappingNode notes = StepUsing(job, "paragon-stats/github-actions/release-notes@");

        Assert.Null(With(checkout, "ref"));
        Assert.Equal("0", With(checkout, "fetch-depth"));
        Assert.Equal("${{ needs.build.outputs.tag }}", With(notes, "tag"));
        Assert.Contains("isImmutable", Workflows.Scalar(steps[^1], "run"), StringComparison.Ordinal);
        Assert.True(steps.IndexOf(notes) < steps.Count - 1);
    }

    // One commit of github-actions holds one python-semantic-release, so the version and its notes come from the same tool.
    [Fact]
    public void Both_release_actions_and_the_vendored_validator_come_from_one_commit()
    {
        string pin = Uses(StepUsing(Job("release"), "paragon-stats/github-actions/release@")).Split('@')[1];
        string check = Workflows.Jobs(Workflows.LoadWorkflow("commitlint.yml")).SelectMany(job => Workflows.Steps(job.Value))
            .Select(step => Workflows.Scalar(step, "run") ?? string.Empty)
            .Single(run => run.Contains("raw.githubusercontent.com", StringComparison.Ordinal));

        Assert.Matches("^[0-9a-f]{40}$", pin);
        Assert.Equal(pin, Uses(StepUsing(Job("notes"), "paragon-stats/github-actions/release-notes@")).Split('@')[1]);
        Assert.Contains($"base=\"https://raw.githubusercontent.com/paragon-stats/github-actions/{pin}\"", check, StringComparison.Ordinal);
        Assert.Contains($"paragon-stats/github-actions@{pin[..7]} ", check, StringComparison.Ordinal);
    }

    private static IEnumerable<KeyValuePair<string, YamlMappingNode>> Jobs() => Workflows.Jobs(Workflows.LoadWorkflow("release.yml"));

    private static YamlMappingNode Job(string name) => Jobs().Single(pair => string.Equals(pair.Key, name, StringComparison.Ordinal)).Value;

    private static IEnumerable<KeyValuePair<string, string>> Permissions(YamlMappingNode job) =>
        ((YamlMappingNode)Workflows.Child(job, "permissions")!).Children.Select(pair => KeyValuePair.Create(((YamlScalarNode)pair.Key).Value!, ((YamlScalarNode)pair.Value).Value!));

    private static string Uses(YamlMappingNode step) => Workflows.Scalar(step, "uses") ?? string.Empty;

    private static string? With(YamlMappingNode step, string key) => Workflows.Child(step, "with") is { } with ? Workflows.Scalar(with, key) : null;

    private static bool IsCheckout(YamlMappingNode step) => Uses(step).StartsWith("actions/checkout@", StringComparison.Ordinal);

    private static YamlMappingNode StepUsing(YamlMappingNode job, string action) =>
        Workflows.Steps(job).Single(step => Uses(step).StartsWith(action, StringComparison.Ordinal));

    private static YamlMappingNode StepWith(YamlMappingNode job, string command) =>
        Workflows.Steps(job).Single(step => Workflows.Scalar(step, "run")?.Contains(command, StringComparison.Ordinal) == true);
}
