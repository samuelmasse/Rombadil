namespace Rombadil;

/// <summary>Environment-bound determinism hash logging options for benchmarks.</summary>
internal record BenchHashConfig
{
    /// <summary>Gets whether to print deterministic workload hashes to standard error.</summary>
    [ConfigOption("Print deterministic SHA-256 hashes for each benchmark workload.")]
    public bool PrintHashes { get; init; }
}
