using Xunit;

// Avaloniaのヘッドレスアプリはプロセス全体で共有されるため、テストを並列実行しない
[assembly: CollectionBehavior(DisableTestParallelization = true)]
