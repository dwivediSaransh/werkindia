global using IndiaWorks.IntegrationTests;

// Bound simultaneous real SQL migrations to keep local and CI resource use predictable.
[assembly: Xunit.CollectionBehavior(MaxParallelThreads = 4)]
