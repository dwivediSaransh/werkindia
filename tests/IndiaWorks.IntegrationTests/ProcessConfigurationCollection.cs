using Xunit;

namespace IndiaWorks.IntegrationTests;

// Design-time factory tests alter process configuration; no other host may read it concurrently.
[CollectionDefinition("Process configuration", DisableParallelization = true)]
public sealed class ProcessConfigurationCollection { }
